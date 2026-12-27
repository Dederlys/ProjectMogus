using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Ninja;
using ProjetMogus.Features.Roles.Sheriff;
using ProjetMogus.Features.Roles.Thief;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Bouclier de début de partie (voir <see cref="FirstShieldRules"/>). L'hôte retient le premier
/// mort de chaque partie, choisit le protégé au début de la suivante et l'annonce à tous avec la
/// durée ; chaque joueur compte ensuite le temps de son côté (sans arrêt, réunion comprise), dessine le contour arc-en-ciel et
/// retire le protégé des cibles de ses boutons qui tuent. Si un meurtre part quand même, il est
/// annulé sans rien déclencher.
/// </summary>
[HarmonyPatch]
public static class FirstShieldState
{
    // Hôte : premier mort de la partie en cours, et celui de la partie d'avant, avec le salon.
    private static (int ClientId, string Name, int GameId)? _firstDeadNow;
    private static (int ClientId, string Name, int GameId)? _firstDeadBefore;

    // Chez tous : le protégé de la partie et le temps qui lui reste.
    private static byte? _shielded;
    private static float _left;
    private static bool _outlined;
    private static bool _blockLogged;
    private static bool _failed;
    private static bool _killBlockFailed;

    // Préparées une fois : le contour est redessiné à chaque image.
    private static Il2CppSystem.Nullable<Color>[]? _rainbow;

    /// <summary>Vrai si ce joueur est sous le bouclier de début de partie en ce moment.</summary>
    public static bool Protects(byte playerId) =>
        _shielded.HasValue && _shielded.Value == playerId && FirstShieldRules.Stands(true, _left, AliveAndPresent(playerId));

    /// <summary>
    /// Chez tous, à la première mort notée d'une partie (meurtre, devinette, bombe, vote, chagrin ;
    /// un départ ne compte pas). Seul l'hôte s'en sert, mais chacun peut le devenir.
    /// </summary>
    public static void NoteFirstDeath(byte playerId)
    {
        try
        {
            var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
            if (info == null || AmongUsClient.Instance == null) return;

            _firstDeadNow = (info.ClientId, info.PlayerName, AmongUsClient.Instance.GameId);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouclier de début de partie : {info.PlayerName} est le premier mort de cette partie ; retenu pour la suivante.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouclier de début de partie : premier mort non retenu : {exception}");
        }
    }

    // Nouvelle partie : le premier mort de la partie finie devient celui « de la partie précédente ».
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _firstDeadBefore = _firstDeadNow;
        _firstDeadNow = null;
        Forget("une nouvelle partie commence");
        _blockLogged = false;
        _failed = false;
        _killBlockFailed = false;
    }

    // Le bouclier ne vit que le temps d'une partie : les numéros de joueur sont redistribués à
    // chaque retour au salon, et un bouclier gardé (partie finie avant la fin de sa durée)
    // dessinerait son contour sur un autre joueur, au salon puis au départ de la carte suivante.
    // Même défaut que le bouclier du Médecin, vu le 26 décembre 2026. Le premier mort retenu par
    // l'hôte n'est pas touché : il sert à la partie suivante.
    private static void Forget(string why)
    {
        if (!_shielded.HasValue) return;

        var id = _shielded.Value;
        var drawn = _outlined;
        End(id);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Bouclier de début de partie : celui de la partie finie est oublié ({why})" +
            (drawn ? $" ; contour effacé sur {NameOf(id)}." : " ; aucun contour à effacer."));
    }

    /// <summary>L'hôte annonce le protégé de la partie et la durée de son bouclier, chez tous.</summary>
    [MethodRpc((uint)ModRpc.FirstShieldSet)]
    public static void RpcFirstShield(this PlayerControl host, byte targetId, float seconds)
    {
        try
        {
            if (AmongUsClient.Instance == null || host.OwnerId != AmongUsClient.Instance.HostId)
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Bouclier de début de partie : annonce de {NameOf(host.PlayerId)} ignorée, ce joueur n'est pas l'hôte.");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("first_shield_set", host, targetId, ("seconds", seconds));

            _shielded = targetId;
            _left = Mathf.Max(0f, seconds);
            _blockLogged = false;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouclier de début de partie : {NameOf(targetId)} est protégé de tout meurtre pendant {_left:0} s " +
                "(le décompte continue en réunion) ; contour arc-en-ciel vu de tous, il n'est pas une cible pour les boutons qui tuent.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouclier de début de partie : annonce non appliquée : {exception}");
        }
    }

    // Chez tous : le temps s'écoule sans arrêt, réunion comprise ; le contour change de teinte.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (!_shielded.HasValue) return;

        try
        {
            // Hors partie (salon, écran de fin) : oublié tout de suite, sans attendre la carte
            // suivante ; même après un abandon du contour.
            if (!FirstShieldRules.KeepsShield(ShipStatus.Instance != null))
            {
                Forget("retour au salon");
                return;
            }

            // Le décompte et la fin du bouclier passent avant le test d'abandon : celui-ci n'arrête
            // que le dessin du contour. Testé plus haut, il arrêtait aussi le temps, et le bouclier
            // protégeait alors jusqu'à la fin de la partie (revue du 26 décembre 2026).
            var id = _shielded.Value;
            _left = FirstShieldRules.Tick(_left, Time.deltaTime);
            var present = AliveAndPresent(id);
            if (!FirstShieldRules.Stands(true, _left, present))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Bouclier de début de partie : celui de {NameOf(id)} est fini " +
                    (present ? "(durée écoulée)." : "(ce joueur est mort — vote, devinette, chagrin, erreur de tir — ou parti)."));
                End(id);
                return;
            }

            if (_failed) return;

            SetOutline(id, true);
            _outlined = true;
        }
        catch (Exception exception)
        {
            // Une seule ligne, même si le décompte, qui continue après un abandon, échoue à son tour.
            if (_failed) return;

            _failed = true;
            ProjetMogusPlugin.Logger.LogError(
                $"Bouclier de début de partie : contour abandonné pour cette partie (le bouclier protège toujours, jusqu'à la fin de sa durée) : {exception}");
        }
    }

    // Le jeu choisit la cible du bouton de meurtre à chaque image : le protégé n'en est pas une.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(KillButton), nameof(KillButton.SetTarget))]
    public static void AfterKillTarget(KillButton __instance)
    {
        if (!_shielded.HasValue || _killBlockFailed) return;

        try
        {
            var target = __instance.currentTarget;
            if (target == null || !Protects(target.PlayerId)) return;

            // Rappel avec une cible nulle : le jeu efface lui-même le contour et grise le bouton.
            __instance.SetTarget(null);
            if (_blockLogged) return;

            _blockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouclier de début de partie : {NameOf(target.PlayerId)} retiré des cibles du bouton de meurtre (bouton grisé, aucun délai consommé).");
        }
        catch (Exception exception)
        {
            // Une seule ligne : ce patch passe à chaque image. Le meurtre lui-même reste annulé.
            _killBlockFailed = true;
            ProjetMogusPlugin.Logger.LogError(
                $"Bouclier de début de partie : cible du bouton de meurtre non retirée, abandonné pour cette partie (un coup sur le protégé reste annulé) : {exception}");
        }
    }

    // Une image plus tard : MiraAPI relance le délai du bouton juste après le clic.
    private static IEnumerator CoGiveButtonBack()
    {
        yield return null;
        GiveButtonBack();
    }

    // Chez le tueur : son bouton de rôle redevient utilisable. Le bouton Tuer du jeu n'est pas
    // concerné, son délai ne part qu'après un meurtre réussi.
    private static void GiveButtonBack()
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var role = local.Data.Role;
            if (role is SheriffRole) CustomButtonSingleton<SheriffShootButton>.Instance.SetTimer(0f);
            else if (role is ThiefRole) CustomButtonSingleton<ThiefStealButton>.Instance.SetTimer(0f);
            else if (role is NinjaRole) CustomButtonSingleton<NinjaButton>.Instance.SetTimer(0f);
            else return;

            ProjetMogusPlugin.Logger.LogInfo("Bouclier de début de partie : bouton de rôle du tueur rendu tout de suite, le coup n'a rien fait.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouclier de début de partie : bouton du tueur non rendu : {exception}");
        }
    }

    private static void End(byte playerId)
    {
        _shielded = null;
        _left = 0f;
        if (!_outlined) return;

        _outlined = false;
        SetOutline(playerId, false);
    }

    private static void SetOutline(byte playerId, bool on)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        var player = info != null ? info.Object : null;
        if (player == null || player.cosmetics == null) return;

        player.cosmetics.SetOutline(on, Rainbow()[FirstShieldRules.HueIndex(Time.time)]);
    }

    private static Il2CppSystem.Nullable<Color>[] Rainbow()
    {
        if (_rainbow != null) return _rainbow;

        var colors = new Il2CppSystem.Nullable<Color>[FirstShieldRules.HueSteps];
        for (var index = 0; index < colors.Length; index++)
        {
            colors[index] = new Il2CppSystem.Nullable<Color>(Color.HSVToRGB(index / (float)colors.Length, 0.85f, 1f));
        }

        _rainbow = colors;
        return colors;
    }

    private static bool AliveAndPresent(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null && !info.IsDead && !info.Disconnected;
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
        // Hôte, quand la première manche commence (fin de l'introduction) : choix du protégé.
        [RegisterEvent]
        public static void OnRoundStart(RoundStartEvent e)
        {
            if (!e.TriggeredByIntro || AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

            try
            {
                var options = OptionGroupSingleton<MiscOptions>.Instance;
                // Réglage « Surprise » : il annule celui-ci, personne n'est protégé.
                var mode = Surprise.SurpriseMode.IsOn() ? FirstShieldMode.Nobody : options.FirstShield;
                var seconds = options.FirstShieldDuration;
                var host = PlayerControl.LocalPlayer;
                if (host == null) return;

                var players = new List<(byte PlayerId, int ClientId, string Name)>();
                foreach (var player in PlayerControl.AllPlayerControls)
                {
                    var data = player != null ? player.Data : null;
                    if (data == null || data.IsDead || data.Disconnected) continue;

                    players.Add((data.PlayerId, data.ClientId, data.PlayerName));
                }

                // Le premier mort d'un autre salon ne compte pas.
                (int ClientId, string Name)? previous = _firstDeadBefore.HasValue && _firstDeadBefore.Value.GameId == AmongUsClient.Instance.GameId
                    ? (_firstDeadBefore.Value.ClientId, _firstDeadBefore.Value.Name)
                    : null;
                var chosen = FirstShieldRules.Pick(mode, previous, players, count => UnityEngine.Random.Range(0, count));
                var why = FirstShieldRules.Explain(mode, previous.HasValue, chosen.HasValue);
                if (!chosen.HasValue)
                {
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Bouclier de début de partie : hôte, personne n'est protégé ({why}" +
                        (previous.HasValue ? $" : {previous.Value.Name}" : string.Empty) + ").");
                    return;
                }

                ProjetMogusPlugin.Logger.LogInfo(
                    $"Bouclier de début de partie : hôte, {NameOf(chosen.Value)} est protégé pendant {seconds:0} s ({why}) ; annoncé à tous.");
                host.RpcFirstShield(chosen.Value, seconds);
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Bouclier de début de partie : protégé non choisi : {exception}");
            }
        }

        // Ceinture et bretelles : les boutons ne visent déjà plus le protégé. Si un meurtre part
        // quand même (bouclier posé pendant le clic, écart entre deux joueurs), il est annulé, sans
        // éclair ni bruitage, et le bouton du tueur lui est rendu.
        [RegisterEvent]
        public static void OnBeforeMurder(BeforeMurderEvent e)
        {
            if (!_shielded.HasValue) return;

            try
            {
                var target = e.Target;
                var killer = e.Source;
                if (target == null || killer == null) return;
                if (!FirstShieldRules.Blocks(target.PlayerId == _shielded.Value, Protects(target.PlayerId), killer.PlayerId == target.PlayerId)) return;

                e.Cancel();
                // Journal de partie : ce meurtre arrêté n'est connu que du jeu du tueur, qui le rapporte à l'hôte.
                if (killer == PlayerControl.LocalPlayer) ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.KillBlocked, target.PlayerId, ProjetMogus.Journal.JournalFactRules.ByFirstShield);
                else ProjetMogus.Journal.GameJournal.MurderStopped(killer.PlayerId, target.PlayerId, "first_shield");
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Bouclier de début de partie : meurtre de {NameOf(target.PlayerId)} par {NameOf(killer.PlayerId)} annulé " +
                    $"(encore {_left:0} s de bouclier) ; ni mort, ni téléportation, ni délai consommé.");
                if (killer == PlayerControl.LocalPlayer) Coroutines.Start(CoGiveButtonBack());
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Bouclier de début de partie : meurtre non contrôlé : {exception}");
            }
        }
    }
}
