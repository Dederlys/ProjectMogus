using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using Hazel;
using ProjetMogus.Features.Roles.Engineer;
using ProjetMogus.Features.Roles.Guesser;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Features.Roles.Medium;
using ProjetMogus.Features.Roles.Ninja;
using ProjetMogus.Features.Roles.PortalMaker;
using UnityEngine;

namespace ProjetMogus.Journal;

/// <summary>
/// Suite du journal de partie : ce que l'hôte voit passer sur la carte (lot 2), les actions de
/// rôle annoncées à tous (lot 3) et le relevé des positions deux fois par seconde (lot 4).
/// </summary>
/// <remarks>
/// Les actions sur un système de la carte sont écrites telles que le jeu les reçoit (octets
/// bruts) : c'est la lecture du journal qui les interprète, pas le mod. Les sabotages sont suivis
/// à part, sur l'état des systèmes, pour dater leur début et leur fin sans dépendre du sens de ces
/// octets. Ce que seul un joueur sait (console ouverte, tâche commencée, rôle annoncé par le
/// Devin…) n'est pas ici : il faudrait le lui faire envoyer à l'hôte (lot 5).
/// </remarks>
public static partial class GameJournal
{
    // Systèmes dont l'activité est un sabotage, sur l'une ou l'autre carte.
    private static readonly SystemTypes[] SabotageTypes =
    {
        SystemTypes.Electrical, SystemTypes.Comms, SystemTypes.Reactor, SystemTypes.Laboratory,
        SystemTypes.LifeSupp, SystemTypes.MushroomMixupSabotage, SystemTypes.HeliSabotage,
    };

    private static readonly List<(SystemTypes Type, IActivatable System, bool Active, float Since)> Watched = new();
    private static readonly Dictionary<SystemTypes, byte> LastTouch = new();
    private static readonly List<(byte Id, float X, float Y, int Flags)> Samples = new();
    private static readonly StringBuilder SampleText = new(512);

    private static bool _watching;
    private static byte? _lastCaller;
    private static float _lastCallAt;
    private static float _nextSample;
    private static int _sinceFlush;

    // Dernière action écrite par la variante « un octet » de ShipStatus.UpdateSystem : si le jeu
    // passe ensuite par la variante « message » pour la même action, elle n'est pas écrite deux fois.
    private static int _amountFrame = -1;
    private static SystemTypes _amountSystem;
    private static byte _amountPlayer;

    private static void ResetShip()
    {
        Watched.Clear();
        LastTouch.Clear();
        Samples.Clear();
        _watching = false;
        _lastCaller = null;
        _lastCallAt = 0f;
        _nextSample = 0f;
        _sinceFlush = 0;
        _amountFrame = -1;
    }

    // ---- Carte -------------------------------------------------------------------------------

    // Une fois par partie : le contour des salles et la place des évents, pour retrouver après
    // coup la salle d'un relevé de position et dessiner la relecture.
    private static void WriteMap()
    {
        try
        {
            var ship = ShipStatus.Instance;
            if (ship == null) return;

            var rooms = new List<object>();
            if (ship.AllRooms != null)
            {
                foreach (var room in ship.AllRooms)
                {
                    var area = room != null ? room.roomArea : null;
                    if (room == null || area == null || !area.isActiveAndEnabled) continue;

                    var bounds = area.bounds;
                    rooms.Add(new object[] { room.RoomId.ToString(), bounds.center.x, bounds.center.y, bounds.size.x, bounds.size.y });
                }
            }

            var vents = new List<object>();
            if (ship.AllVents != null)
            {
                foreach (var vent in ship.AllVents)
                {
                    if (vent == null) continue;

                    var at = vent.transform.position;
                    vents.Add(new object[] { vent.Id, at.x, at.y });
                }
            }

            Record("map", ("rooms", rooms), ("vents", vents));
        }
        catch (Exception exception)
        {
            Fail("map", exception);
        }
    }

    // ---- Systèmes de la carte ----------------------------------------------------------------

    /// <summary>Hôte : un joueur agit sur un système, variante du jeu à un seul octet (ses propres actions).</summary>
    public static void SystemUpdated(SystemTypes system, PlayerControl? player, byte amount)
    {
        if (_file == null || player == null) return;

        try
        {
            _amountFrame = Time.frameCount;
            _amountSystem = system;
            _amountPlayer = player.PlayerId;
            WriteSystem(system, player.PlayerId, new List<object> { amount });
        }
        catch (Exception exception)
        {
            Fail("system", exception);
        }
    }

    /// <summary>
    /// Hôte : un joueur agit sur un système, variante du jeu qui reçoit un message (les actions
    /// des autres joueurs). Les octets sont lus dans le tampon sans faire avancer la lecture :
    /// le jeu lit ensuite son message comme si de rien n'était.
    /// </summary>
    public static void SystemUpdated(SystemTypes system, PlayerControl? player, MessageReader? message)
    {
        if (_file == null || player == null || message == null) return;

        try
        {
            if (_amountFrame == Time.frameCount && _amountSystem == system && _amountPlayer == player.PlayerId) return;

            var bytes = new List<object>();
            var buffer = message.Buffer;
            var first = message.Offset + message.Position;
            var count = Math.Min(message.BytesRemaining, GameJournalRules.MaxSystemBytes);
            if (buffer != null)
            {
                for (var index = 0; index < count && first + index < buffer.Length; index++) bytes.Add(buffer[first + index]);
            }

            WriteSystem(system, player.PlayerId, bytes);
        }
        catch (Exception exception)
        {
            Fail("system", exception);
        }
    }

    private static void WriteSystem(SystemTypes system, byte player, List<object> bytes)
    {
        if (system == SystemTypes.Sabotage)
        {
            _lastCaller = player;
            _lastCallAt = Time.realtimeSinceStartup;
        }
        else
        {
            LastTouch[system] = player;
        }

        Record("system", ("system", system.ToString()), ("player", player), ("bytes", bytes), ("round", _round), ("in_meeting", _meetingOpen));
    }

    /// <summary>Hôte : les portes d'une salle sont fermées (le jeu ne dit pas par qui).</summary>
    public static void DoorsClosed(SystemTypes room)
    {
        if (_file == null) return;

        try
        {
            Record("doors_closed", ("room", room.ToString()), ("round", _round));
        }
        catch (Exception exception)
        {
            Fail("doors_closed", exception);
        }
    }

    // Deux fois par seconde : un système de sabotage qui s'allume ou s'éteint.
    private static void WatchSabotages(float now)
    {
        if (!_watching)
        {
            // Une seule recherche par partie, même si elle ne trouve rien.
            _watching = true;
            var ship = ShipStatus.Instance;
            var systems = ship != null ? ship.Systems : null;
            if (systems == null) return;

            foreach (var type in SabotageTypes)
            {
                if (!systems.ContainsKey(type)) continue;

                var system = systems[type];
                var activatable = system != null ? system.TryCast<IActivatable>() : null;
                if (activatable != null) Watched.Add((type, activatable, false, 0f));
            }
        }

        for (var index = 0; index < Watched.Count; index++)
        {
            var (type, system, wasActive, since) = Watched[index];
            var active = system.IsActive;
            var change = GameJournalRules.ChangeOf(wasActive, active);
            if (change == GameJournalRules.SabotageChange.None) continue;

            Watched[index] = (type, system, active, active ? now : since);
            if (change == GameJournalRules.SabotageChange.Started)
            {
                // Ce qui touchera ce système à partir d'ici est une réparation.
                LastTouch.Remove(type);
                Record(
                    "sabotage_start", ("kind", type.ToString()), ("by", GameJournalRules.Saboteur(_lastCaller, now - _lastCallAt)),
                    ("round", _round), ("in_meeting", _meetingOpen));
            }
            else
            {
                Record(
                    "sabotage_end", ("kind", type.ToString()), ("duration", now - since),
                    ("last_player", LastTouch.TryGetValue(type, out var who) ? who : null), ("round", _round), ("in_meeting", _meetingOpen));
            }
        }
    }

    // ---- Évents, tâches, déplacements, discussion ---------------------------------------------

    /// <summary>Chez tous : un joueur entre dans un évent ou en sort.</summary>
    public static void VentUsed(PlayerPhysics? physics, int ventId, bool enters)
    {
        if (_file == null) return;

        try
        {
            var player = physics != null ? physics.myPlayer : null;
            if (player == null) return;

            Record("vent", ("player", player.PlayerId), ("vent", ventId), ("direction", enters ? "enter" : "exit"), ("round", _round));
        }
        catch (Exception exception)
        {
            Fail("vent", exception);
        }
    }

    /// <summary>Chez tous : un joueur finit une tâche.</summary>
    public static void TaskDone(PlayerControl? player, PlayerTask? task)
    {
        if (_file == null || player == null || task == null) return;

        try
        {
            Record(
                "task", ("player", player.PlayerId), ("task", task.Id), ("type", task.TaskType.ToString()),
                ("room", task.StartAt.ToString()), ("round", _round), ("at", Where(player)));
        }
        catch (Exception exception)
        {
            Fail("task", exception);
        }
    }

    /// <summary>Chez tous : un joueur prend une échelle, la tyrolienne ou la plateforme.</summary>
    public static void Moved(string kind, PlayerControl? player, bool? fromTop)
    {
        if (_file == null || player == null) return;

        try
        {
            Record("move", ("kind", kind), ("player", player.PlayerId), ("from_top", fromTop), ("round", _round), ("at", Where(player)));
        }
        catch (Exception exception)
        {
            Fail("move", exception);
        }
    }

    /// <summary>
    /// Chez tous : une ligne arrive dans la discussion. Qui écrit et quand, jamais le texte. La
    /// discussion des Amoureux n'est pas ici : elle a sa propre action, sans texte non plus.
    /// </summary>
    public static void ChatAdded(PlayerControl? source, string? text, bool censored)
    {
        if (_file == null || source == null || text == null) return;

        try
        {
            if (text.StartsWith(LoversChat.Mark, StringComparison.Ordinal)) return;

            // « censure » : vrai pour un message de joueur ; le mod écrit ses propres notes (rapport
            // du Détective, du Médecin…) sans censure, au nom du joueur local.
            Record(
                "chat", ("player", source.PlayerId), ("length", text.Length), ("censored", censored),
                ("round", _round), ("in_meeting", _meetingOpen));
        }
        catch (Exception exception)
        {
            Fail("chat", exception);
        }
    }

    // ---- Actions de rôle ---------------------------------------------------------------------

    /// <summary>
    /// Une action de rôle annoncée à tous les joueurs, écrite à l'endroit où le mod l'applique :
    /// qui, sur qui, où, et ce que l'action a de particulier.
    /// </summary>
    public static void Action(string kind, PlayerControl? actor, byte? target = null, params (string Key, object? Value)[] more)
    {
        if (_file == null) return;

        try
        {
            WriteAction(kind, actor != null ? actor.PlayerId : null, actor, target, more);
        }
        catch (Exception exception)
        {
            Fail("action", exception);
        }
    }

    /// <summary>La même, quand l'auteur n'est connu que par son numéro.</summary>
    public static void Action(string kind, byte actor, byte? target = null, params (string Key, object? Value)[] more)
    {
        if (_file == null) return;

        try
        {
            var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(actor) : null;
            WriteAction(kind, actor, info != null ? info.Object : null, target, more);
        }
        catch (Exception exception)
        {
            Fail("action", exception);
        }
    }

    private static void WriteAction(string kind, byte? actor, PlayerControl? player, byte? target, (string Key, object? Value)[] more)
    {
        var fields = new List<(string Key, object? Value)>
        {
            ("kind", kind),
            ("player", actor),
            ("target", target),
            ("round", _round),
            ("in_meeting", _meetingOpen),
            ("at", player != null ? Where(player) : null),
        };
        fields.AddRange(more);
        Record("action", fields.ToArray());
    }

    // ---- Faits connus d'un seul joueur ----------------------------------------------------------

    /// <summary>
    /// Hôte : un joueur rapporte un fait que lui seul connaît (voir <see cref="JournalFacts"/>).
    /// Le message ne porte que des numéros ; c'est ici qu'ils deviennent des noms en clair, et que
    /// l'hôte ajoute où ce joueur se trouve.
    /// </summary>
    public static void Fact(PlayerControl? sender, Fact fact)
    {
        if (_file == null || sender == null) return;

        try
        {
            if (fact.Kind == FactKind.Invalid)
            {
                // Message illisible : dit une seule fois, puis ignoré pour le reste de la partie.
                Fail("fact_unreadable", new InvalidOperationException($"fait illisible reçu du joueur {sender.PlayerId}"));
                return;
            }

            var fields = new List<(string Key, object? Value)>
            {
                ("kind", JournalFactRules.Snake(fact.Kind.ToString())),
                ("player", sender.PlayerId),
                ("round", _round),
                ("in_meeting", _meetingOpen),
                ("at", Where(sender)),
            };
            if (JournalFactRules.FieldsOf(fact.Kind).HasFlag(FactFields.Target)) fields.Add(("target", fact.Target));

            switch (fact.Kind)
            {
                case FactKind.DoorsClosed:
                    fields.Add(("room", ((SystemTypes)fact.Code).ToString()));
                    break;
                case FactKind.TaskOpened:
                case FactKind.TaskClosed:
                    fields.Add(("task", fact.Number));
                    fields.Add(("type", ((TaskTypes)fact.Code).ToString()));
                    break;
                case FactKind.WindowOpened:
                case FactKind.WindowClosed:
                    fields.Add(("window", JournalFactRules.WindowName(fact.Code, fact.Text)));
                    break;
                case FactKind.KillBlocked:
                    fields.Add(("by", fact.Code == JournalFactRules.ByFirstShield ? "first_shield" : "other"));
                    break;
                case FactKind.MediumAnswer:
                    var hint = (MediumHint)JournalFactRules.MediumHintOf(fact.Code);
                    fields.Add(("hint", hint.ToString()));
                    fields.Add(("extra", JournalFactRules.MediumExtraOf(fact.Code)));
                    if (hint is MediumHint.VictimRole or MediumHint.KillerRole) fields.Add(("role", RoleKey((RoleTypes)fact.Number)));
                    else if (hint == MediumHint.KillerColor) fields.Add(("color", fact.Number == 1 ? "light" : "dark"));
                    break;
                case FactKind.BountyKill:
                    fields.Add(("on_bounty", fact.Code == 1));
                    break;
                case FactKind.DetectiveReport:
                    fields.Add(("learned", JournalFactRules.LearnedName(fact.Code)));
                    break;
                case FactKind.TrapperList:
                    fields.Add(("trap", fact.Code));
                    break;
                case FactKind.PortalLog:
                    fields.Add(("passages", fact.Code));
                    break;
                case FactKind.EngineerRepair:
                    var repaired = new List<object>();
                    foreach (var sabotage in JournalFactRules.RepairsOf(fact.Code)) repaired.Add(((Sabotage)sabotage).ToString());
                    fields.Add(("repaired", repaired));
                    break;
                case FactKind.NinjaStrike:
                    fields.Add(("outcome", ((NinjaStrike)fact.Code).ToString()));
                    break;
                case FactKind.GuesserGuess:
                    fields.Add(("role", RoleKey((RoleTypes)fact.Number)));
                    fields.Add(("outcome", ((GuessOutcome)fact.Code).ToString()));
                    break;
            }

            Record("fact", fields.ToArray());
        }
        catch (Exception exception)
        {
            Fail("fact", exception);
        }
    }

    // Où est ce joueur : [x, y, salle].
    private static object?[] Where(PlayerControl player)
    {
        Vector2 at = player.GetTruePosition();
        var room = PortalState.RoomOf(at);
        return new object?[] { at.x, at.y, room.HasValue ? ((SystemTypes)room.Value.Room).ToString() : null };
    }

    // ---- Relevé deux fois par seconde ----------------------------------------------------------

    /// <summary>
    /// Appelé à chaque image chez tous : ne fait quelque chose que chez l'hôte, journal ouvert,
    /// deux fois par seconde. Suit les sabotages, puis relève la position de tous les joueurs,
    /// sauf pendant l'introduction et les réunions (personne ne bouge).
    /// </summary>
    public static void Tick()
    {
        if (_file == null) return;

        var now = Time.realtimeSinceStartup;
        if (now < _nextSample) return;

        _nextSample = now + GameJournalRules.SampleSeconds;
        if (_ended || _round == 0) return;

        if (StillRecording("sabotage"))
        {
            try
            {
                WatchSabotages(now);
            }
            catch (Exception exception)
            {
                Fail("sabotage", exception);
            }
        }

        if (_meetingOpen || !StillRecording("p")) return;

        try
        {
            Sample(now);
        }
        catch (Exception exception)
        {
            Fail("p", exception);
        }
    }

    // Une ligne courte, sans salle, écrite dans un tampon gardé d'un relevé à l'autre ; le
    // fichier n'est poussé sur le disque que tous les quelques relevés.
    private static void Sample(float now)
    {
        Samples.Clear();
        var players = PlayerControl.AllPlayerControls;
        for (var index = 0; index < players.Count; index++)
        {
            var player = players[index];
            var data = player != null ? player.Data : null;
            if (player == null || data == null || data.Disconnected) continue;

            Vector2 at = player.GetTruePosition();
            Samples.Add((player.PlayerId, at.x, at.y, GameJournalRules.Flags(data.IsDead, player.inVent)));
        }

        GameJournalRules.PositionsLine(SampleText, now - _start, Samples);
        _file!.WriteLine(SampleText);
        _lines++;
        if (++_sinceFlush < GameJournalRules.SamplesPerFlush) return;

        _file.Flush();
        _sinceFlush = 0;
    }
}
