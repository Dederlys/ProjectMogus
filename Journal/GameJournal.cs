using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AmongUs.GameOptions;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.PluginLoading;
using MiraAPI.Roles;
using ProjetMogus.Features.GameSummary;
using ProjetMogus.Features.MeetingInfo;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Arsonist;
using ProjetMogus.Features.Roles.Jester;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Features.Roles.PortalMaker;
using ProjetMogus.Features.Roles.Vulture;
using ProjetMogus.Features.Surprise;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Journal;

/// <summary>
/// Journal d'évènements d'une partie (demande de l'utilisateur, 27 décembre 2026) : de quoi la
/// rejouer et en tirer des statistiques sans recouper trois journaux. Écrit chez l'hôte seul, qui
/// voit passer les réunions, les votes et les sabotages de tous : un fichier par partie dans
/// <see cref="GameJournalRules.Folder"/>, à côté du fichier de config du mod, une ligne JSON par
/// évènement. La forme des lignes suit <see cref="GameJournalRules"/>.
/// </summary>
/// <remarks>
/// Ce fichier : en-tête, joueurs, rôles, tâches reçues, morts, meurtres arrêtés par le bouclier
/// du Médecin, réunions, votes, éliminations, départs, fin et gagnants ; la position et la salle
/// de tous les joueurs à chaque mort, à chaque signalement et à chaque début de manche. La suite
/// (systèmes de la carte, sabotages, évents, tâches, actions de rôle, relevé des positions) est
/// dans GameJournal.Ship.cs. Rien n'est envoyé aux autres joueurs et rien ne change le jeu : une
/// erreur ne coupe que son type d'évènement, une erreur de fichier arrête le journal, jamais la partie.
/// Limite connue : si l'hôte change en cours de partie, le journal s'arrête là.
/// </remarks>
public static partial class GameJournal
{
    private static readonly Dictionary<byte, int> ButtonsUsed = new();
    private static readonly Dictionary<string, byte> IdsByName = new();
    private static readonly List<object> FinalStates = new();

    // Types d'évènement coupés pour cette partie après une erreur : le reste du journal continue.
    private static readonly HashSet<string> FailedKinds = new();

    private static StreamWriter? _file;
    private static string _path = string.Empty;
    private static float _start;
    private static int _lines;
    private static int _round;
    private static int _meeting;
    private static bool _meetingOpen;

    // Fin de partie écrite : la carte peut avoir disparu sans que la partie soit interrompue.
    private static bool _ended;

    /// <summary>Vrai chez l'hôte pendant une partie dont le journal est ouvert.</summary>
    public static bool IsOpen => _file != null;

    // ---- Début -------------------------------------------------------------------------------

    /// <summary>Hôte, quand la partie commence (rôles et tâches distribués) : ouvre le fichier.</summary>
    public static void Begin()
    {
        try
        {
            if (_file != null) Close("interrupted", "new_game_started", "une nouvelle partie commence avant la fin de la précédente");

            var client = AmongUsClient.Instance;
            var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
            if (client == null || !client.AmHost || options == null || GameData.Instance == null) return;

            // À côté du fichier de config du mod : seul dossier sûr d'être inscriptible, y compris sur Android.
            var folder = Path.GetDirectoryName(ProjetMogusPlugin.Settings.ConfigFilePath);
            if (string.IsNullOrEmpty(folder)) return;

            folder = Path.Combine(folder, GameJournalRules.Folder);
            Directory.CreateDirectory(folder);

            var now = DateTime.Now;
            var map = ((MapNames)options.MapId).ToString();
            _path = Path.Combine(folder, GameJournalRules.FileName(now, map));
            // Chaque évènement est poussé sur le disque dès qu'il est écrit : un plantage du jeu
            // garde tout ce qui précède. Seuls les relevés de position attendent (voir Sample).
            _file = new StreamWriter(_path, false, new UTF8Encoding(false));
            _start = Time.realtimeSinceStartup;
            _lines = 0;
            _round = 0;
            _meeting = 0;
            _meetingOpen = false;
            _ended = false;
            ButtonsUsed.Clear();
            IdsByName.Clear();
            FinalStates.Clear();
            FailedKinds.Clear();
            ResetShip();

            Write(
                "game",
                ("schema", GameJournalRules.Schema),
                ("mod", ProjetMogusPlugin.Version),
                ("edition", Visuals.EditionName),
                ("date", now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)),
                ("map", map),
                ("map_id", options.MapId),
                ("network", client.NetworkMode.ToString()),
                ("surprise", SurpriseMode.IsOn()),
                ("game_settings", GameSettings(options)),
                ("mod_settings", ModSettings()));
            var players = Players(client);
            Write("players", ("players", players));
            ProjetMogusPlugin.Logger.LogInfo(
                $"Journal de partie : ouvert pour {players.Count} joueur(s) sur {map} ({_path}) ; une ligne par évènement, écrite par l'hôte seul.");
        }
        catch (Exception exception)
        {
            // Sans en-tête, le fichier ne se lit pas : tout le journal de cette partie est abandonné.
            Fail("game", exception, stops: true);
        }
    }

    private static List<(string Key, object? Value)> GameSettings(IGameOptions options)
    {
        var settings = new List<(string Key, object? Value)>();
        try
        {
            settings.Add(("impostors", options.NumImpostors));
            settings.Add(("kill_cooldown", options.GetFloat(FloatOptionNames.KillCooldown)));
            settings.Add(("kill_distance", options.GetInt(Int32OptionNames.KillDistance)));
            settings.Add(("speed", options.GetFloat(FloatOptionNames.PlayerSpeedMod)));
            settings.Add(("crew_vision", options.GetFloat(FloatOptionNames.CrewLightMod)));
            settings.Add(("impostor_vision", options.GetFloat(FloatOptionNames.ImpostorLightMod)));
            settings.Add(("emergency_meetings", options.GetInt(Int32OptionNames.NumEmergencyMeetings)));
            settings.Add(("emergency_cooldown", options.GetInt(Int32OptionNames.EmergencyCooldown)));
            settings.Add(("discussion_time", options.GetInt(Int32OptionNames.DiscussionTime)));
            settings.Add(("voting_time", options.GetInt(Int32OptionNames.VotingTime)));
            settings.Add(("common_tasks", options.GetInt(Int32OptionNames.NumCommonTasks)));
            settings.Add(("short_tasks", options.GetInt(Int32OptionNames.NumShortTasks)));
            settings.Add(("long_tasks", options.GetInt(Int32OptionNames.NumLongTasks)));
            settings.Add(("task_bar_mode", options.GetInt(Int32OptionNames.TaskBarMode)));
            settings.Add(("visual_tasks", options.GetBool(BoolOptionNames.VisualTasks)));
            settings.Add(("confirm_ejects", options.GetBool(BoolOptionNames.ConfirmImpostor)));
            settings.Add(("anonymous_votes", options.GetBool(BoolOptionNames.AnonymousVotes)));
        }
        catch (Exception exception)
        {
            // Un réglage que ce mode de jeu ne connaît pas : on garde ceux déjà lus.
            ProjetMogusPlugin.Logger.LogWarning($"Journal de partie : réglages du jeu lus en partie seulement ({settings.Count}) : {exception.Message}");
        }

        return settings;
    }

    // Tous les réglages du mod, par groupe, sous leur clé de traduction (elle ne dépend pas de la
    // langue). Voie publique de MiraAPI : le mod retrouvé par son identifiant, puis ses réglages.
    private static List<object> ModSettings()
    {
        var groups = new List<object>();
        try
        {
            var plugin = MiraPluginManager.GetPluginByGuid(ProjetMogusPlugin.Id);
            if (plugin == null) return groups;

            var byGroup = new Dictionary<AbstractOptionGroup, (List<(string Key, object? Value)> Values, HashSet<string> Taken)>();
            foreach (var option in plugin.Options)
            {
                var group = option != null ? option.ParentGroup : null;
                if (option == null || group == null) continue;

                if (!byGroup.TryGetValue(group, out var entry))
                {
                    entry = (new List<(string Key, object? Value)>(), new HashSet<string>());
                    byGroup[group] = entry;
                    var owner = group.OptionableType;
                    groups.Add(new (string Key, object? Value)[]
                    {
                        ("group", group.GroupName),
                        ("for", owner != null ? GameJournalRules.StableName(owner.Name) : null),
                        ("settings", entry.Values),
                    });
                }

                entry.Values.Add((GameJournalRules.UniqueKey(option.Title, entry.Taken), ValueOf(option)));
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Journal de partie : réglages du mod lus en partie seulement ({groups.Count} groupe(s)) : {exception.Message}");
        }

        return groups;
    }

    // La valeur est typée (nombre, case, choix) : lue par sa propriété publique « Value ». Un
    // réglage illisible ne fait pas perdre les autres.
    private static object? ValueOf(IModdedOption option)
    {
        try
        {
            return option.GetType().GetProperty("Value")?.GetValue(option);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Journal de partie : réglage « {option.Title} » non lu : {exception.Message}");
            return null;
        }
    }

    // Un joueur de test n'a pas de connexion : pas de plateforme.
    private static string? PlatformOf(AmongUsClient client, int clientId)
    {
        try
        {
            var connection = client.GetClient(clientId);
            return connection != null && connection.PlatformData != null ? connection.PlatformData.Platform.ToString() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static List<object> Players(AmongUsClient client)
    {
        var players = new List<object>();
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null) continue;

            byte id = info.PlayerId;
            IdsByName[info.PlayerName] = id;
            var outfit = info.DefaultOutfit;
            var colorId = outfit != null ? outfit.ColorId : -1;
            string? hex = null;
            if (colorId >= 0 && colorId < Palette.PlayerColors.Length)
            {
                var color = Palette.PlayerColors[colorId];
                hex = MeetingInfoRule.Hex(color.r, color.g, color.b);
            }

            var roleType = info.RoleType;
            players.Add(new (string Key, object? Value)[]
            {
                ("id", id),
                ("name", info.PlayerName),
                ("color", colorId),
                ("color_hex", hex),
                ("platform", PlatformOf(client, info.ClientId)),
                ("host", info.ClientId == client.HostId),
                ("role", RoleKey(roleType)),
                ("team", RoleJournal.TeamKeyOf(roleType)),
            });
        }

        return players;
    }

    // Nom du rôle qui ne dépend pas de la langue : la classe du rôle du mod, ou le nom du jeu.
    internal static string RoleKey(RoleTypes roleType) =>
        CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null
            ? GameJournalRules.StableName(custom.GetType().Name)
            : roleType.ToString();

    /// <summary>Nom du rôle de vivant de ce joueur qui ne dépend pas de la langue, ou « ? » s'il est inconnu.</summary>
    public static string RoleKeyOf(byte playerId) => RoleMemory.RoleOf(playerId) is { } role ? RoleKey(role) : "?";

    // ---- Manches -----------------------------------------------------------------------------

    /// <summary>MiraAPI annonce un début de manche : fin de l'introduction, ou reprise après une réunion.</summary>
    public static void RoundStarted(bool byIntro)
    {
        if (_file == null) return;

        try
        {
            if (!GameJournalRules.OpensRound(byIntro, _meetingOpen, _round)) return;

            // Première manche : les tâches, les modificateurs et le couple sont tous distribués.
            if (_round == 0)
            {
                Record("start", ("players", Loadouts()));
                WriteMap();
            }

            _meetingOpen = false;
            _round++;
            Record("round", ("number", _round), ("positions", Positions()));
        }
        catch (Exception exception)
        {
            Fail("round", exception);
        }
    }

    private static List<object> Loadouts()
    {
        var players = new List<object>();
        var ship = ShipStatus.Instance;
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null) continue;

            var tasks = new List<object>();
            if (info.Tasks != null && ship != null)
            {
                for (var index = 0; index < info.Tasks.Count; index++)
                {
                    var given = info.Tasks[index];
                    if (given == null) continue;

                    var task = ship.GetTaskById(given.TypeId);
                    tasks.Add(new (string Key, object? Value)[]
                    {
                        ("id", given.Id),
                        ("type", task != null ? task.TaskType.ToString() : null),
                        ("room", task != null ? task.StartAt.ToString() : null),
                        ("length", task != null ? task.Length.ToString() : null),
                    });
                }
            }

            var modifiers = new List<object>();
            var player = info.Object;
            var component = player != null ? player.GetModifierComponent() : null;
            if (component != null)
            {
                foreach (var modifier in component.ActiveModifiers)
                {
                    if (modifier != null) modifiers.Add(GameJournalRules.StableName(modifier.GetType().Name));
                }
            }

            // Les Amoureux ne sont pas un modificateur de MiraAPI : le couple est tenu par le mod.
            byte id = info.PlayerId;
            players.Add(new (string Key, object? Value)[]
            {
                ("id", id),
                ("tasks", tasks),
                ("modifiers", modifiers),
                ("lover_of", LoversState.PartnerOf(id)),
            });
        }

        return players;
    }

    // ---- Morts -------------------------------------------------------------------------------

    /// <summary>Une mort vient d'être notée pour le résumé (voir <see cref="DeathLog.Note"/>).</summary>
    public static void Death(byte victim, DeathCause cause, byte? by)
    {
        if (_file == null) return;

        try
        {
            Record("death", ("victim", victim), ("cause", cause), ("by", by), ("round", _round), ("in_meeting", _meetingOpen), ("positions", Positions()));
        }
        catch (Exception exception)
        {
            Fail("death", exception);
        }
    }

    /// <summary>Un meurtre a été arrêté par le bouclier du Médecin (annoncé à tous les joueurs).</summary>
    public static void MurderStopped(byte killer, byte target, string by)
    {
        if (_file == null) return;

        try
        {
            Record("kill_blocked", ("killer", killer), ("target", target), ("by", by), ("round", _round), ("positions", Positions()));
        }
        catch (Exception exception)
        {
            Fail("kill_blocked", exception);
        }
    }

    /// <summary>Un joueur change de rôle en cours de partie (Voleur, Adjoint promu…).</summary>
    public static void RoleSet(byte player, RoleTypes roleType)
    {
        if (_file == null) return;

        try
        {
            Record("role", ("player", player), ("role", RoleKey(roleType)), ("team", RoleJournal.TeamKeyOf(roleType)), ("round", _round));
        }
        catch (Exception exception)
        {
            Fail("role", exception);
        }
    }

    /// <summary>Un joueur quitte la partie.</summary>
    public static void PlayerLeft(byte? player, string? name, string reason)
    {
        if (_file == null) return;

        try
        {
            Record("player_left", ("player", player), ("name", name), ("reason", reason), ("round", _round));
        }
        catch (Exception exception)
        {
            Fail("player_left", exception);
        }
    }

    // ---- Réunions ----------------------------------------------------------------------------

    /// <summary>
    /// Le jeu annonce une réunion : qui l'appelle, pour quel corps ou par le bouton, et où est
    /// chacun à cet instant, avant que les joueurs soient ramenés à la table.
    /// </summary>
    public static void MeetingCalled(PlayerControl reporter, NetworkedPlayerInfo? body)
    {
        if (_file == null || _meetingOpen || reporter == null) return;

        try
        {
            _meetingOpen = true;
            _meeting++;
            byte caller = reporter.PlayerId;
            int? used = null;
            int? left = null;
            object? bodyAt = null;
            if (body == null)
            {
                // Le jeu ne dit ce compte qu'au joueur lui-même : l'hôte compte les appels qu'il voit.
                ButtonsUsed.TryGetValue(caller, out var before);
                used = before + 1;
                ButtonsUsed[caller] = used.Value;
                var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
                if (options != null) left = GameJournalRules.ButtonsLeft(options.GetInt(Int32OptionNames.NumEmergencyMeetings), used.Value);
            }
            else
            {
                bodyAt = BodyPosition(body.PlayerId);
            }

            Record(
                "meeting",
                ("number", _meeting),
                ("round", _round),
                ("by", caller),
                ("kind", body == null ? "button" : "body"),
                ("body", body != null ? body.PlayerId : null),
                ("body_position", bodyAt),
                ("buttons_used", used),
                ("buttons_left", left),
                ("positions", Positions()));
        }
        catch (Exception exception)
        {
            Fail("meeting", exception);
        }
    }

    /// <summary>L'écran de réunion s'ouvre : la discussion commence.</summary>
    public static void MeetingOpened() => Simple("meeting_open");

    /// <summary>Un joueur vote (ordre et instant de chaque vote).</summary>
    public static void Vote(byte voter, byte suspect, bool refused)
    {
        if (_file == null) return;

        try
        {
            Record("vote", ("number", _meeting), ("voter", voter), ("target", Target(suspect)), ("refused", refused));
        }
        catch (Exception exception)
        {
            Fail("vote", exception);
        }
    }

    /// <summary>
    /// Le vote est clos : les voix telles qu'elles comptent, après le second vote du Maire,
    /// l'échange de l'Échangeur et le Départage, et le joueur qu'elles désignent.
    /// </summary>
    public static void VotesCounted(IReadOnlyList<(byte Voter, byte Suspect)> votes, byte? exiled)
    {
        if (_file == null) return;

        try
        {
            var list = new List<object>();
            foreach (var (voter, suspect) in votes) list.Add(new object[] { voter, Target(suspect) });
            Record("votes", ("number", _meeting), ("votes", list), ("exiled", exiled));
        }
        catch (Exception exception)
        {
            Fail("votes", exception);
        }
    }

    /// <summary>L'écran d'élimination commence : le joueur éliminé, ou personne.</summary>
    public static void Ejection(byte? exiled, bool tie)
    {
        if (_file == null) return;

        try
        {
            Record("ejection", ("number", _meeting), ("player", exiled), ("tie", tie));
        }
        catch (Exception exception)
        {
            Fail("ejection", exception);
        }
    }

    /// <summary>L'écran de réunion se ferme.</summary>
    public static void MeetingClosed() => Simple("meeting_end");

    private static void Simple(string kind)
    {
        if (_file == null) return;

        try
        {
            Record(kind, ("number", _meeting));
        }
        catch (Exception exception)
        {
            Fail(kind, exception);
        }
    }

    private static object Target(byte suspect) =>
        GameJournalRules.VoteTarget(suspect, PlayerVoteArea.SkippedVote, PlayerVoteArea.HasNotVoted, PlayerVoteArea.MissedVote, PlayerVoteArea.DeadVote);

    // ---- Fin ---------------------------------------------------------------------------------

    /// <summary>État final d'un joueur, lu par le résumé de fin de partie pendant qu'il le dresse.</summary>
    public static void FinalState(
        byte player, RoleTypes roleType, bool alive, bool left, DeathCause? cause, byte? by,
        int tasksDone, int tasksTotal, bool tasksShown, bool wasThief, bool wasRobbed, bool promoted)
    {
        if (_file == null) return;

        FinalStates.Add(new (string Key, object? Value)[]
        {
            ("id", player),
            ("role", RoleKey(roleType)),
            ("team", RoleJournal.TeamKeyOf(roleType)),
            ("alive", alive),
            ("left", left),
            ("cause", cause),
            ("by", by),
            ("tasks_done", tasksDone),
            ("tasks", tasksTotal),
            ("tasks_counted", tasksShown),
            ("former_thief", wasThief),
            ("robbed", wasRobbed),
            ("promoted_deputy", promoted),
        });
    }

    /// <summary>La partie s'arrête : sa raison et l'état final de chacun, tant que les joueurs existent.</summary>
    public static void Ended(EndGameResult? result)
    {
        if (_file == null) return;

        try
        {
            var reason = result != null ? (int)result.GameOverReason : -1;
            Record("end", ("reason", ReasonName(reason)), ("reason_id", reason), ("rounds", _round), ("meetings", _meeting), ("players", new List<object>(FinalStates)));
            _ended = true;
        }
        catch (Exception exception)
        {
            Fail("end", exception);
        }
        finally
        {
            FinalStates.Clear();
        }
    }

    /// <summary>L'écran de fin est construit : les gagnants sont arrêtés, le fichier est fermé.</summary>
    public static void Winners()
    {
        if (_file == null) return;

        try
        {
            var ids = new List<object?>();
            var names = new List<object>();
            var winners = EndGameResult.CachedWinners;
            if (winners != null)
            {
                for (var index = 0; index < winners.Count; index++)
                {
                    var winner = winners[index];
                    if (winner == null) continue;

                    names.Add(winner.PlayerName);
                    ids.Add(IdsByName.TryGetValue(winner.PlayerName, out var id) ? id : null);
                }
            }

            Record("winners", ("players", ids), ("names", names));
            Close(null, "ended", "partie terminée");
        }
        catch (Exception exception)
        {
            Fail("winners", exception);
        }
    }

    private static string ReasonName(int reason)
    {
        var game = new Dictionary<int, string>();
        foreach (var value in Enum.GetValues(typeof(GameOverReason))) game[(int)(GameOverReason)value] = value.ToString() ?? string.Empty;

        var mod = new Dictionary<int, string>
        {
            [(int)CustomGameOver.GameOverReason<ArsonistGameOver>()] = "Arsonist",
            [(int)CustomGameOver.GameOverReason<JesterGameOver>()] = "Jester",
            [(int)CustomGameOver.GameOverReason<LoversGameOver>()] = "Lovers",
            [(int)CustomGameOver.GameOverReason<VultureGameOver>()] = "Vulture",
            [(int)CustomGameOver.GameOverReason<SurpriseGameOver>()] = "Surprise",
        };
        return GameJournalRules.ReasonName(reason, game, mod);
    }

    // ---- Positions ---------------------------------------------------------------------------

    private static List<object> Positions()
    {
        var positions = new List<object>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null || player.Data.Disconnected) continue;

            Vector2 at = player.GetTruePosition();
            var room = PortalState.RoomOf(at);
            positions.Add(GameJournalRules.Position(
                player.PlayerId, at.x, at.y, player.Data.IsDead, player.inVent,
                room.HasValue ? ((SystemTypes)room.Value.Room).ToString() : null, room.HasValue && room.Value.Nearby));
        }

        return positions;
    }

    // Où est le corps signalé : [x, y, salle], ou rien s'il n'est plus sur la carte.
    private static object? BodyPosition(byte victim)
    {
        foreach (var body in Corpses.Current())
        {
            if (body == null || body.ParentId != victim) continue;

            Vector2 at = body.TruePosition;
            var room = PortalState.RoomOf(at);
            return new object?[] { at.x, at.y, room.HasValue ? ((SystemTypes)room.Value.Room).ToString() : null };
        }

        return null;
    }

    // ---- Écriture ----------------------------------------------------------------------------

    private static void Record(string kind, params (string Key, object? Value)[] fields)
    {
        if (!StillRecording(kind)) return;

        Write(kind, fields);
    }

    // Faux si ce type d'évènement ne s'écrit pas (ou plus) ; ferme le journal quand la partie
    // n'est plus celle de l'hôte ou n'existe plus.
    private static bool StillRecording(string kind)
    {
        if (_file == null || FailedKinds.Contains(kind)) return false;

        var client = AmongUsClient.Instance;
        if (client == null || !client.AmHost)
        {
            Close("host_lost", "not_host", "ce joueur n'est plus l'hôte : il ne voit plus les votes ni les sabotages des autres");
            return false;
        }

        // Carte disparue sans fin de partie : l'hôte a quitté la partie, ou elle a été coupée.
        if (!_ended && ShipStatus.Instance == null)
        {
            Close("interrupted", "map_gone", $"la carte n'est plus là au moment d'écrire « {kind} »");
            return false;
        }

        return true;
    }

    private static void Write(string kind, params (string Key, object? Value)[] fields)
    {
        _file!.WriteLine(GameJournalRules.Line(Time.realtimeSinceStartup - _start, kind, fields));
        _file.Flush();
        _lines++;
        _sinceFlush = 0;
    }

    // Ferme le fichier ; « kind » donné : une dernière ligne dit par un code pourquoi le journal
    // s'arrête là. La phrase, elle, va au journal du mod.
    private static void Close(string? kind, string code, string why)
    {
        var file = _file;
        _file = null;
        if (file == null) return;

        try
        {
            if (kind != null)
            {
                file.WriteLine(GameJournalRules.Line(Time.realtimeSinceStartup - _start, kind, new (string Key, object? Value)[] { ("why", code) }));
                _lines++;
            }

            file.Dispose();
            ProjetMogusPlugin.Logger.LogInfo($"Journal de partie : fermé ({why}), {_lines} ligne(s), {_round} manche(s), {_meeting} réunion(s) : {_path}");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Journal de partie : fichier mal fermé ({why}) : {exception}");
        }
    }

    // Une erreur ne coupe que son type d'évènement, dit une seule fois au journal du mod et dans
    // le fichier (pour que la lecture sache ce qui manque). Une erreur de fichier, ou « stops »,
    // arrête le journal de la partie. Dans tous les cas le jeu continue.
    private static void Fail(string kind, Exception exception, bool stops = false)
    {
        if (!stops && !GameJournalRules.IsFileError(exception) && _file != null)
        {
            if (!FailedKinds.Add(kind)) return;

            ProjetMogusPlugin.Logger.LogError(
                $"Journal de partie : évènement « {kind} » non écrit ; ce type d'évènement n'est plus écrit pour cette partie, le reste du journal continue ({_path}) : {exception}");
            try
            {
                Write("error", ("event", kind), ("error", exception.GetType().Name));
                return;
            }
            catch (Exception second)
            {
                exception = second;
            }
        }

        if (_file == null) return;

        ProjetMogusPlugin.Logger.LogError(
            $"Journal de partie : évènement « {kind} » non écrit ; le journal de cette partie s'arrête là ({_lines} ligne(s) gardée(s), {_path}) : {exception}");
        var file = _file;
        _file = null;
        try
        {
            file?.Dispose();
        }
        catch (Exception)
        {
            // Le fichier est déjà perdu : l'erreur d'origine vient d'être écrite.
        }
    }
}
