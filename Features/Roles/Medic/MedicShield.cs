using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Roles;
using ProjetMogus.Localization;
using ProjetMogus.Features.Maps.Layout;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Features.Roles.Thief;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Medic;

/// <summary>
/// Bouclier du Médecin, connu de tous les joueurs : qui est protégé, par qui, et si le
/// bouclier est déjà actif. Le jeu du Médecin envoie la pose à tous (Reactor) ; ensuite chaque
/// joueur applique les mêmes règles (<see cref="MedicRules"/>) : meurtre annulé, contour
/// dessiné ou non, éclair à la tentative. S'y ajoute le rapport du Médecin : en signalant un
/// corps, il apprend depuis combien de temps la victime est morte.
/// </summary>
[HarmonyPatch]
public static class MedicShield
{
    private static readonly Dictionary<byte, float> KillTimes = new();

    private static byte? _shielded;
    private static byte? _medic;
    private static bool _active;
    private static bool _meetingPassed;
    private static float _placedAt;
    private static bool _seenLogged;
    private static byte? _outlined;
    private static bool _failed;

    private static MedicOptions Options => OptionGroupSingleton<MedicOptions>.Instance;

    /// <summary>Joueur sous bouclier actif, ou nul. Sert aux autres rôles (Chasseur de primes, Devin).</summary>
    public static byte? Protected => IsProtecting() ? _shielded : null;

    /// <summary>Le Médecin pose son bouclier sur ce joueur, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.MedicShield)]
    public static void RpcMedicShield(this PlayerControl medic, byte targetId)
    {
        try
        {
            var activation = Options.Activation;
            _shielded = targetId;
            _medic = medic.PlayerId;
            ProjetMogus.Journal.GameJournal.Action("medic_shield_placed", medic, targetId);
            _active = MedicRules.ActiveOnClick(activation);
            _meetingPassed = false;
            _placedAt = Time.time;
            _seenLogged = false;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Médecin : {NameOf(medic.PlayerId)} pose son bouclier sur {NameOf(targetId)} ; " +
                (_active ? "il protège tout de suite" : "il ne protégera qu'après la prochaine réunion") +
                $" (réglage « {activation} »), contour vu par « {Options.ShowShield} » après {Options.DisplayDelay:0} s (Médecin et fantômes : tout de suite), " +
                    $"perdu à la mort du Médecin : {(Options.ShieldLostOnDeath ? "oui" : "non")}.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médecin : bouclier non posé : {exception}");
        }
    }

    /// <summary>Une tentative de meurtre vient d'être arrêtée par le bouclier : éclair chez qui de droit, bruitage de refus chez le tueur seul.</summary>
    [MethodRpc((uint)ModRpc.MedicAttempt)]
    public static void RpcMedicShieldAttempt(this PlayerControl killer, byte targetId)
    {
        try
        {
            Journal.GameJournal.MurderStopped(killer.PlayerId, targetId, "medic_shield");
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var sees = MedicRules.SeesAttempt(
                viewerIsKiller: local.PlayerId == killer.PlayerId,
                viewerIsMedic: _medic.HasValue && local.PlayerId == _medic.Value,
                viewerIsShielded: local.PlayerId == targetId,
                viewerIsDead: local.Data.IsDead,
                medicSees: Options.MedicSeesAttempt,
                shieldedSees: Options.ShieldedSeesAttempt);
            // Comme dans Better Other Roles : le son d'échec n'est joué que chez le tueur.
            var hears = MedicRules.HearsAttempt(local.PlayerId == killer.PlayerId);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Médecin : le bouclier de {NameOf(targetId)} arrête un meurtre de {NameOf(killer.PlayerId)} ; " +
                (sees ? "éclair affiché ici" : "rien d'affiché ici (ni tueur, ni fantôme, ni prévenu par les réglages)") +
                (hears ? ", bruitage de refus joué ici (le tueur seul l'entend)." : ", pas de bruitage ici (le tueur seul l'entend)."));
            if (sees) ScreenFlash.Show(MedicRole.ShieldColor, 0.6f);
            if (hears) DenySound.Play("bouclier du Médecin");
            if (local.PlayerId == killer.PlayerId) Coroutines.Start(CoGiveButtonBack());
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médecin : tentative de meurtre non signalée : {exception}");
        }
    }

    // Une image plus tard : MiraAPI relance le délai du bouton juste après le clic, et chez
    // l'hôte ce signal arrive pendant le clic lui-même.
    private static IEnumerator CoGiveButtonBack()
    {
        yield return null;
        GiveButtonBack();
    }

    // Chez le tueur : son bouton de rôle redevient utilisable, le coup n'a rien fait.
    private static void GiveButtonBack()
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var roleType = local.Data.RoleType;
            var isSheriff = roleType == RoleId.GetType<SheriffRole>();
            var isThief = roleType == RoleId.GetType<ThiefRole>();
            if (!MedicRules.GivesButtonBack(viewerIsKiller: true, isSheriff || isThief))
            {
                ProjetMogusPlugin.Logger.LogInfo("Médecin : le tueur n'a pas frappé avec « Tirer » ni « Voler » : aucun délai de bouton à rendre.");
                return;
            }

            if (isSheriff) CustomButtonSingleton<SheriffShootButton>.Instance.SetTimer(0f);
            else CustomButtonSingleton<ThiefStealButton>.Instance.SetTimer(0f);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Médecin : meurtre arrêté par le bouclier, le bouton « {(isSheriff ? "Tirer" : "Voler")} » est rendu tout de suite (aucun délai consommé, comme dans Better Other Roles).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médecin : bouton du tueur non rendu après un meurtre arrêté par le bouclier : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Forget("une nouvelle partie commence");
        _failed = false;
        try
        {
            CustomButtonSingleton<MedicShieldButton>.Instance.SetUses(1);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médecin : usage du bouclier non remis à 1 : {exception}");
        }
    }

    // Le bouclier ne vit que le temps d'une partie. Les numéros de joueur sont redistribués à
    // chaque retour au salon : un bouclier gardé en mémoire désignerait d'autres joueurs à la
    // partie suivante. Vu le 26 décembre 2026 : gardé jusqu'au départ de la carte suivante, le
    // bouclier de la partie d'avant (Médecin n° 4, protégé n° 0) a fait de ZStorm, devenu n° 4,
    // le « Médecin » pendant une image, et son jeu a dessiné le contour sur Maot, devenu n° 0 ;
    // la remise à zéro oubliait ensuite ce contour sans l'effacer, il restait toute la partie.
    private static void Forget(string why)
    {
        var had = _shielded.HasValue;
        var drawn = _outlined;

        // Effacé avant d'être oublié.
        if (drawn.HasValue) SetOutline(drawn.Value, false);

        _shielded = null;
        _medic = null;
        _active = false;
        _meetingPassed = false;
        _outlined = null;
        KillTimes.Clear();

        if (!had && !drawn.HasValue) return;

        ProjetMogusPlugin.Logger.LogInfo(
            $"Médecin : bouclier de la partie finie oublié ({why})" +
            (drawn.HasValue ? $" ; contour effacé sur {NameOf(drawn.Value)}." : " ; aucun contour à effacer."));
    }

    /// <summary>Le Médecin signale un corps : il apprend depuis combien de temps la victime est morte.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CmdReportDeadBody))]
    public static void BeforeReport(PlayerControl __instance, NetworkedPlayerInfo? target)
    {
        try
        {
            if (target == null || !__instance.AmOwner || !MedicRole.Is(__instance.Data)) return;
            if (!KillTimes.TryGetValue(target.PlayerId, out var killTime))
            {
                ProjetMogusPlugin.Logger.LogInfo($"Médecin : corps de {target.PlayerName} signalé, heure de la mort inconnue (pas un meurtre vu par le mod) ; pas de rapport.");
                return;
            }

            var seconds = MedicRules.SecondsSinceKill(Time.time, killTime);
            var text = Texts.Format(TextKeys.MedicReport, ("%name%", target.PlayerName), ("%seconds%", seconds.ToString()));
            ProjetMogusPlugin.Logger.LogInfo($"Médecin : corps de {target.PlayerName} signalé, mort depuis {seconds} s ; rapport écrit dans la discussion du Médecin seul.");
            ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.MedicReport, target.PlayerId);
            Coroutines.Start(CoReport(text));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Médecin : rapport du corps non écrit : {exception}");
        }
    }

    // Le message est écrit une fois la réunion ouverte, chez le Médecin seulement.
    private static IEnumerator CoReport(string text)
    {
        for (var waited = 0f; waited < 10f && MeetingHud.Instance == null; waited += Time.deltaTime) yield return null;

        var hud = HudManager.Instance;
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance == null || hud == null || hud.Chat == null || local == null) yield break;

        hud.Chat.AddChat(local, text, false);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        try
        {
            // Hors partie (salon, écran de fin) : le bouclier de la partie finie est oublié tout de
            // suite, sans attendre le départ de la carte suivante ; même après un abandon du contour.
            if (!MedicRules.KeepsShield(ShipStatus.Instance != null))
            {
                Forget("retour au salon");
                return;
            }

            if (_failed) return;

            var local = PlayerControl.LocalPlayer;
            byte? wanted = null;
            if (local != null && local.Data != null && _shielded.HasValue && ShieldStands())
            {
                var sees = MedicRules.SeesShield(
                    Options.ShowShield,
                    Options.Activation,
                    _meetingPassed,
                    Time.time - _placedAt,
                    Options.DisplayDelay,
                    viewerIsMedic: _medic.HasValue && local.PlayerId == _medic.Value,
                    viewerIsShielded: local.PlayerId == _shielded.Value,
                    viewerIsDead: local.Data.IsDead);
                // Le contour arc-en-ciel du bouclier de début de partie passe devant, tant qu'il dure.
                if (sees && !Misc.FirstShieldState.Protects(_shielded.Value)) wanted = _shielded;
                if (sees && !_seenLogged)
                {
                    _seenLogged = true;
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Médecin : contour du bouclier de {NameOf(_shielded.Value)} affiché ici, {Time.time - _placedAt:0.0} s après la pose.");
                }
            }

            if (_outlined.HasValue && _outlined != wanted) SetOutline(_outlined.Value, false);

            // Redessiné à chaque image : le jeu efface le contour quand un bouton change de cible.
            if (wanted.HasValue) SetOutline(wanted.Value, true);
            _outlined = wanted;
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Médecin : contour du bouclier abandonné pour cette partie : {exception}");
        }
    }

    // Le bouclier existe encore : le protégé est vivant, et le Médecin aussi si le réglage le demande.
    private static bool ShieldStands()
    {
        if (!_shielded.HasValue) return false;

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(_shielded.Value) : null;
        if (info == null || info.IsDead || info.Disconnected) return false;

        return !(MedicIsDead() && Options.ShieldLostOnDeath);
    }

    private static bool IsProtecting() => _active && ShieldStands();

    private static bool MedicIsDead()
    {
        if (!_medic.HasValue) return false;

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(_medic.Value) : null;
        return info == null || info.IsDead || info.Disconnected;
    }

    // Gardée : le contour est redessiné à chaque image.
    private static Il2CppSystem.Nullable<Color>? _outlineColor;

    private static void SetOutline(byte playerId, bool on)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        var player = info != null ? info.Object : null;
        if (player == null || player.cosmetics == null) return;

        player.cosmetics.SetOutline(on, _outlineColor ??= new Il2CppSystem.Nullable<Color>(MedicRole.ShieldColor));
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Fin de réunion : un bouclier en attente devient actif, un bouclier « visible après une
        // réunion » devient visible. Chaque joueur le fait de son côté, au même moment.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            if (!_shielded.HasValue) return;

            if (!_active)
            {
                _active = true;
                ProjetMogusPlugin.Logger.LogInfo($"Médecin : la réunion est finie, le bouclier de {NameOf(_shielded.Value)} protège maintenant.");
            }

            _meetingPassed = true;
        }

        // Avant un meurtre : chez l'hôte pour un meurtre du jeu, chez tous pour un meurtre du mod
        // (Shérif, Ninja). Seul l'hôte prévient les joueurs, pour un seul éclair.
        [RegisterEvent]
        public static void OnBeforeMurder(BeforeMurderEvent e)
        {
            try
            {
                var target = e.Target;
                var killer = e.Source;
                if (target == null || killer == null) return;

                // Une mort que le protégé s'inflige (Shérif qui s'est trompé) n'est pas une attaque.
                if (!MedicRules.IsAttack(killer.PlayerId, target.PlayerId)) return;
                if (!MedicRules.BlocksMurder(_shielded.HasValue && target.PlayerId == _shielded.Value, _active, MedicIsDead(), Options.ShieldLostOnDeath)) return;

                e.Cancel();
                if (AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost)
                {
                    killer.RpcMedicShieldAttempt(target.PlayerId);
                }
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Médecin : bouclier non appliqué à un meurtre : {exception}");
            }
        }

        // Heure de chaque meurtre, pour le rapport du Médecin.
        [RegisterEvent]
        public static void OnAfterMurder(AfterMurderEvent e)
        {
            if (e.Target != null) KillTimes[e.Target.PlayerId] = Time.time;
        }
    }
}
