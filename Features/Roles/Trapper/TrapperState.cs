using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Trapper;

/// <summary>
/// Les pièges du Trappeur, chez tous les joueurs. Un piège posé est annoncé à tous (message
/// Reactor) ; chaque joueur surveille s'il marche lui-même sur un piège armé et l'annonce à son
/// tour. Assez déclenché, le piège est « révélé » : il ne note plus personne, et à la réunion
/// suivante le Trappeur reçoit dans sa discussion la liste mélangée des joueurs notés ; le piège
/// est alors retiré. Comme dans Better Other Roles, seuls le Trappeur, les fantômes et les
/// joueurs pris le voient, révélé ou non. Les décisions suivent <see cref="TrapperRules"/>.
/// </summary>
[HarmonyPatch]
public static class TrapperState
{
    // Bruit de fer du piège (Visuals.TrapSound) : entendu du Trappeur quand il le pose et du
    // joueur pris quand il se referme, de personne d'autre, comme dans Better Other Roles.
    private const float TrapSoundVolume = 0.8f;
    private static bool _soundFailed;

    private static readonly HudLine Line = new("ProjetMogusTrapperLine", TrapperRole.Color);
    private static readonly List<Trap> Traps = new();
    private static readonly System.Random Dice = new();

    private static byte _nextId;
    private static float _meetingEndedAt = -1000f;
    private static bool _failed;

    // Chez le Trappeur : pièges disponibles, et tâches finies au dernier relevé.
    private static int _charges = TrapperRules.InitialCharges;
    private static int _tasksDone;

    private static TrapperOptions Options => OptionGroupSingleton<TrapperOptions>.Instance;

    /// <summary>Pièges que le Trappeur local peut encore poser.</summary>
    public static int Charges => _charges;

    /// <summary>Le Trappeur local pose un piège : un de moins en réserve. Faux s'il n'en avait plus.</summary>
    public static bool Spend()
    {
        if (_charges <= 0) return false;

        _charges--;
        return true;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Forget();
        _failed = false;
        _soundFailed = false;
    }

    // Les pièges ne vivent que le temps d'une partie. Gardés jusqu'au départ de la carte suivante,
    // ils restaient armés à leur ancien emplacement pendant la première image de cette carte : un
    // joueur qui s'y trouvait était pris, retenu, et annoncé pris à tous (revue du 26 décembre
    // 2026, après le contour du Médecin resté d'une partie à l'autre). Oubliés dès le salon.
    private static void Forget()
    {
        var count = Traps.Count;
        foreach (var trap in Traps) trap.Destroy();
        Traps.Clear();
        _nextId = 0;
        _meetingEndedAt = -1000f;
        _charges = TrapperRules.InitialCharges;
        _tasksDone = 0;
        if (count > 0) ProjetMogusPlugin.Logger.LogInfo($"Trappeur : {count} piège(s) de la partie finie oublié(s).");
    }

    /// <summary>Le Trappeur pose un piège à cet endroit, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.TrapperPlace)]
    public static void RpcTrapperPlace(this PlayerControl trapper, Vector2 position)
    {
        try
        {
            if (!TrapperRole.Is(trapper.Data) || trapper.Data.IsDead || MeetingHud.Instance != null)
            {
                ProjetMogusPlugin.Logger.LogWarning($"Trappeur : piège de {NameOf(trapper.PlayerId)} refusé (pas le Trappeur vivant, ou réunion en cours).");
                return;
            }

            var trap = new Trap(_nextId++, position, Time.time);
            ProjetMogus.Journal.GameJournal.Action("trap_placed", trapper, null, ("x", position.x), ("y", position.y));
            Traps.Add(trap);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Trappeur : piège n° {trap.Id + 1} posé par {NameOf(trapper.PlayerId)} en ({position.x:0.0} ; {position.y:0.0}) ; " +
                $"armé dans {Options.ArmDelay:0} s, rayon {TrapperRules.Radius:0.##}, révélé après {(int)Options.TriggersToReveal} joueur(s)" +
                (trapper.AmOwner ? $" ; il lui reste {_charges} piège(s)." : "."));

            // Le Trappeur entend son piège se poser, lui seul : comme dans Better Other Roles,
            // où le bouton joue ce même son.
            if (trapper == PlayerControl.LocalPlayer) PlayTrapSound("chez le Trappeur, à la pose");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Trappeur : piège non posé : {exception}");
        }
    }

    /// <summary>Ce joueur vient de marcher sur ce piège : noté chez tous.</summary>
    [MethodRpc((uint)ModRpc.TrapperTrigger)]
    public static void RpcTrapperTrigger(this PlayerControl caught, byte trapId)
    {
        try
        {
            var trap = Find(trapId);
            if (trap == null || trap.Caught.Contains(caught.PlayerId)) return;

            trap.Caught.Add(caught.PlayerId);
            ProjetMogus.Journal.GameJournal.Action("trap_triggered", caught, null, ("trap", trapId));
            var needed = (int)Options.TriggersToReveal;
            var revealed = TrapperRules.IsRevealed(trap.Caught.Count, needed);
            var newly = revealed && !trap.Revealed;
            trap.Revealed = revealed;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Trappeur : {NameOf(caught.PlayerId)} marche sur le piège n° {trap.Id + 1} ({trap.Caught.Count} joueur(s) noté(s) sur {needed})" +
                (newly ? " : le piège est plein, il ne prend plus personne (toujours invisible pour les autres) ; la liste ira au Trappeur à la prochaine réunion." : "."));

            var hold = Options.HoldTime;
            // Le joueur local seulement : un joueur de test appartient à l'hôte sans être lui.
            if (caught == PlayerControl.LocalPlayer) PlayTrapSound("chez le joueur pris");
            if (caught == PlayerControl.LocalPlayer && TrapperRules.Holds(hold))
            {
                ProjetMogusPlugin.Logger.LogInfo($"Trappeur : le piège retient le joueur local {hold:0} s (réglage) ; il le voit maintenant, même non révélé.");
                Coroutines.Start(CoHold(hold));
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Trappeur : déclenchement du piège non noté : {exception}");
        }
    }

    // Chez le joueur pris, ou chez le Trappeur qui pose : jamais chez les autres. Un son qui manque
    // ou ne se charge pas ne gêne pas le piège : une ligne au journal, puis plus d'essai.
    private static void PlayTrapSound(string where)
    {
        if (_soundFailed || !Constants.ShouldPlaySfx() || SoundManager.Instance == null) return;

        try
        {
            SoundManager.Instance.PlaySound(Visuals.TrapSound.LoadAsset(), false, TrapSoundVolume, null);
            ProjetMogusPlugin.Logger.LogInfo($"Trappeur : bruit du piège joué {where}.");
        }
        catch (Exception exception)
        {
            _soundFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Trappeur : bruit du piège impossible à jouer, le piège marche sans : {exception}");
        }
    }

    // Le joueur pris ne peut plus bouger pendant la durée réglée ; une réunion ou sa mort le libère.
    private static IEnumerator CoHold(float seconds)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) yield break;

        var until = Time.time + seconds;
        if (local.NetTransform != null) local.NetTransform.Halt();
        while (local != null && local.Data != null
            && TrapperRules.HoldContinues(until - Time.time, !local.Data.IsDead, MeetingHud.Instance != null))
        {
            local.moveable = false;
            yield return null;
        }

        if (local != null) local.moveable = true;
    }

    // Chaque image, chez chaque joueur : pièges montrés selon ce qu'il a le droit de voir, et
    // contrôle « est-ce que je marche sur un piège armé ». Chez le Trappeur : réserve de pièges.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        try
        {
            // Hors partie (salon, écran de fin) : pièges oubliés tout de suite, même après un abandon.
            if (ShipStatus.Instance == null)
            {
                Line.Hide();
                Forget();
                return;
            }

            if (_failed) return;

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null)
            {
                Line.Hide();
                return;
            }

            var dead = local.Data.IsDead;
            var isTrapper = TrapperRole.Is(local.Data);
            var inMeeting = MeetingHud.Instance != null;
            var armDelay = Options.ArmDelay;

            if (isTrapper && !dead) UpdateCharges(local.Data);
            if (isTrapper && !dead && !inMeeting)
            {
                Line.Show(TextKeys.TrapperHud, (Count: _charges, Max: (int)Options.MaxCharges),
                    static (text, values) => text.Replace("%count%", values.Count.ToString()).Replace("%max%", values.Max.ToString()));
            }
            else
            {
                Line.Hide();
            }

            Vector2 position = local.GetTruePosition();
            foreach (var trap in Traps)
            {
                var armed = TrapperRules.IsArmed(Time.time - trap.PlacedAt, Time.time - _meetingEndedAt, armDelay);
                var caught = trap.Caught.Contains(local.PlayerId);
                trap.Show(TrapperRules.Opacity(isTrapper, dead, armed, caught), Visuals.TrapOnMap);

                if (inMeeting) continue;

                var distance = Vector2.Distance(position, trap.Position);
                if (!TrapperRules.Catches(armed, trap.Revealed, !dead, isTrapper, local.inVent, caught, distance)) continue;

                // Traité aussitôt ici : le joueur est noté avant l'image suivante.
                local.RpcTrapperTrigger(trap.Id);
            }

            if (!inMeeting) WatchTestPlayers(armDelay);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Trappeur : suivi des pièges abandonné pour cette partie : {exception}");
        }
    }

    // Les joueurs de test n'ont pas de jeu à eux pour se surveiller : l'hôte le fait à leur place.
    private static void WatchTestPlayers(float armDelay)
    {
        if (Traps.Count == 0 || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || !player.isDummy || player.Data == null) continue;

            Vector2 position = player.GetTruePosition();
            foreach (var trap in Traps)
            {
                var armed = TrapperRules.IsArmed(Time.time - trap.PlacedAt, Time.time - _meetingEndedAt, armDelay);
                var distance = Vector2.Distance(position, trap.Position);
                if (!TrapperRules.Catches(armed, trap.Revealed, !player.Data.IsDead, TrapperRole.Is(player.Data), player.inVent, trap.Caught.Contains(player.PlayerId), distance)) continue;

                player.RpcTrapperTrigger(trap.Id);
            }
        }
    }

    // Un piège de plus chaque fois que le nombre de tâches finies atteint un multiple du réglage.
    private static void UpdateCharges(NetworkedPlayerInfo trapper)
    {
        var done = 0;
        var tasks = trapper.Tasks;
        if (tasks != null)
        {
            for (var index = 0; index < tasks.Count; index++)
            {
                if (tasks[index].Complete) done++;
            }
        }

        var max = (int)Options.MaxCharges;
        var perCharge = (int)Options.TasksPerCharge;
        while (_tasksDone < done)
        {
            _tasksDone++;
            var before = _charges;
            _charges = TrapperRules.ChargesAfterTask(_charges, max, _tasksDone, perCharge);
            if (_tasksDone % Math.Max(1, perCharge) != 0) continue;

            ProjetMogusPlugin.Logger.LogInfo(_charges > before
                ? $"Trappeur : {_tasksDone} tâche(s) finie(s), un piège de plus : {_charges} sur {max}."
                : $"Trappeur : {_tasksDone} tâche(s) finie(s), mais la réserve est pleine ({max}) : le piège gagné est perdu.");
        }
    }

    // Liste mélangée (l'ordre de passage ne se devine pas) de ce que le réglage permet de savoir.
    private static string Report(Trap trap)
    {
        var kind = Options.InfoType;
        var items = new List<string>();
        foreach (var id in trap.Caught)
        {
            items.Add(kind switch
            {
                TrapInfo.Name => NameOf(id),
                TrapInfo.GoodOrEvil => Texts.Get(TrapperRules.IsEvil(RoleMemory.WasImpostor(id), NeutralGhosts.WasNeutral(id))
                    ? TextKeys.TrapperEvil
                    : TextKeys.TrapperGood),
                _ => RoleMemory.RoleNameOf(id),
            });
        }

        for (var index = items.Count - 1; index > 0; index--)
        {
            var other = Dice.Next(index + 1);
            (items[index], items[other]) = (items[other], items[index]);
        }

        var text = Texts.Format(TextKeys.TrapperReport, ("%number%", (trap.Id + 1).ToString()), ("%list%", string.Join(", ", items)));
        ProjetMogusPlugin.Logger.LogInfo(
            $"Trappeur : rapport du piège n° {trap.Id + 1} (réglage « {kind} », {trap.Caught.Count} joueur(s), ordre mélangé) écrit dans sa discussion : {text}");
        ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.TrapperList, null, (byte)trap.Id);
        return text;
    }

    private static IEnumerator CoWrite(List<string> lines)
    {
        for (var waited = 0f; waited < 10f && MeetingHud.Instance == null; waited += Time.deltaTime) yield return null;

        var hud = HudManager.Instance;
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance == null || hud == null || hud.Chat == null || local == null) yield break;

        foreach (var line in lines) hud.Chat.AddChat(local, line, false);
    }

    private static Trap? Find(byte trapId)
    {
        foreach (var trap in Traps)
        {
            if (trap.Id == trapId) return trap;
        }

        return null;
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    private sealed class Trap
    {
        private GameObject? _object;
        private SpriteRenderer? _renderer;

        public Trap(byte id, Vector2 position, float placedAt)
        {
            Id = id;
            Position = position;
            PlacedAt = placedAt;
        }

        public byte Id { get; }
        public Vector2 Position { get; }
        public float PlacedAt { get; }
        public List<byte> Caught { get; } = new();
        public bool Revealed { get; set; }

        // Posé au sol, sous les joueurs ; créé seulement chez qui a le droit de le voir.
        public void Show(float opacity, LoadableAsset<Sprite> image)
        {
            if (opacity <= 0f)
            {
                if (_object != null && _object.activeSelf) _object.SetActive(false);
                return;
            }

            if (_object == null)
            {
                _object = new GameObject("ProjetMogusTrap");
                _object.transform.position = new Vector3(Position.x, Position.y, (Position.y / 1000f) + 0.002f);
                _renderer = _object.AddComponent<SpriteRenderer>();
                _renderer.sprite = image.LoadAsset();
            }

            if (!_object.activeSelf) _object.SetActive(true);
            if (_renderer != null && Mathf.Abs(_renderer.color.a - opacity) > 0.001f) _renderer.color = new Color(1f, 1f, 1f, opacity);
        }

        public void Destroy()
        {
            if (_object != null) Object.Destroy(_object);
            _object = null;
            _renderer = null;
        }
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Réunion : chez le Trappeur, la liste de chaque piège révélé part dans sa discussion ; chez
        // tous, les pièges révélés sont retirés.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            try
            {
                var local = PlayerControl.LocalPlayer;
                var tellsLocal = local != null && local.Data != null && !local.Data.IsDead && TrapperRole.Is(local.Data);
                var lines = new List<string>();

                for (var index = Traps.Count - 1; index >= 0; index--)
                {
                    var trap = Traps[index];
                    if (!trap.Revealed) continue;

                    if (tellsLocal) lines.Insert(0, Report(trap));
                    trap.Destroy();
                    Traps.RemoveAt(index);
                }

                if (lines.Count > 0) Coroutines.Start(CoWrite(lines));
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Trappeur : rapport des pièges non écrit : {exception}");
            }
        }

        // Fin de réunion : les pièges restants se réarment après le délai réglé.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e) => _meetingEndedAt = Time.time;
    }
}
