using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Misc;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Distribution;
using ProjetMogus.Features.TestPlayers;
using ProjetMogus.Journal;
using UnityEngine;

namespace ProjetMogus.Features.Surprise;

/// <summary>
/// Réglage « Surprise » (demande de l'utilisateur, 24 décembre 2026) : tout le monde est
/// imposteur, chacun peut tuer n'importe qui, le dernier survivant gagne. Personne ne voit les
/// autres comme imposteurs : à l'introduction chacun est seul, et seul son propre pseudo est
/// rouge. Les règles sont dans <see cref="SurpriseRules"/> ; ici, les branchements sur le jeu.
/// </summary>
/// <remarks>
/// Coché, le réglage annule les autres réglages du mod, sauf ceux des cartes (rotation,
/// aménagements, réglages par carte, évents sur la carte) :
/// <list type="bullet">
/// <item>rôles : <see cref="RoleDistributionPatches"/> donne « Imposteur » à tous, sans tirage,
/// et l'outil de test ne force aucun rôle (<see cref="HostRolePatches"/>) ;</item>
/// <item>modificateurs et Amoureux : pas de tirage (<see cref="OneModifier"/>, LoversState) ;</item>
/// <item>divers : pas de bouclier de début de partie, familiers des morts montrés comme dans le
/// jeu ; le dézoom des fantômes ne concerne déjà pas les imposteurs.</item>
/// </list>
/// Les réglages des tâches n'ont plus d'objet (personne n'a de tâches), ceux du jeu lui-même
/// (délai et distance de meurtre, vision, réunions) restent ceux de l'hôte.
/// Fin de partie : le jeu donnerait la victoire aux imposteurs dès la première image (aucun
/// équipier) ; toutes ses fins sont retenues par l'évènement public de MiraAPI, et l'hôte compte
/// les vivants quatre fois par seconde.
/// </remarks>
[HarmonyPatch]
public static class SurpriseMode
{
    // L'hôte compte les vivants, et chaque joueur relit le réglage, quatre fois par seconde.
    private const float CheckInterval = 0.25f;

    // Réglage en marche et vaisseau présent, relu quatre fois par seconde : pour ce qui passe à
    // chaque image (cible du bouton Tuer, fins de partie retenues).
    private static bool _active;
    private static float _nextCheck;

    // Hôte : la première manche a commencé ; avant, on ne compte pas les vivants.
    private static bool _roundStarted;
    private static bool _endAnnounced;

    private static bool _blockLogged;
    private static bool _readFailed;
    private static bool _checkFailed;
    private static bool _targetFailed;
    private static bool _nameFailed;
    private static bool _blockFailed;

    /// <summary>
    /// Vrai si le réglage « Surprise » de l'hôte joue pour la partie en cours ou à venir, chez
    /// l'hôte comme chez les autres joueurs (MiraAPI leur transmet les réglages).
    /// </summary>
    public static bool IsOn()
    {
        try
        {
            // Le moins cher d'abord : presque toujours décoché.
            if (!OptionGroupSingleton<MiscOptions>.Instance.Surprise) return false;

            return SurpriseRules.IsOn(true, RoleDistributionPatches.IsClassicMode(), TutorialManager.InstanceExists);
        }
        catch (Exception exception)
        {
            if (!_readFailed)
            {
                _readFailed = true;
                ProjetMogusPlugin.Logger.LogError($"Surprise : réglage illisible, tenu pour décoché : {exception}");
            }

            return false;
        }
    }

    // --- Rôles : tout le monde imposteur, chez l'hôte --------------------------------------------

    /// <summary>
    /// Hôte, à la place du tirage des rôles : « Imposteur » pour chaque joueur présent, vivant et
    /// connecté (les mêmes joueurs que le tirage par camp), joueurs de test compris.
    /// </summary>
    internal static void GiveEveryoneImpostor()
    {
        var players = new List<PlayerControl>();
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null || info.Object == null || info.Disconnected || info.IsDead) continue;
            players.Add(info.Object);
        }

        var names = new List<string>();
        var failures = new StringBuilder();
        foreach (var player in players)
        {
            // Une erreur sur un joueur ne doit pas priver les autres de leur rôle.
            try
            {
                player.RpcSetRole(RoleTypes.Impostor, false);
                names.Add(player.Data.PlayerName);
            }
            catch (Exception exception)
            {
                failures.Append($"\n  joueur {player.PlayerId} : rôle Imposteur non donné ({exception.Message})");
            }
        }

        DecisionJournal.Record(
            $"Surprise : réglage coché, pas de tirage des rôles. {names.Count} joueur(s), tous Imposteurs : {string.Join(", ", names)}.\n" +
            "  Annulés pour cette partie : répartition des rôles, rôles du mod et du jeu, modificateurs, Amoureux, rôles forcés de l'outil de test, bouclier de début de partie, familiers des morts cachés.\n" +
            "  Gardés : rotation et aménagements des cartes, réglages par carte.\n" +
            "  Chacun se voit seul imposteur ; tout joueur vivant est une cible ; la partie s'arrête au dernier survivant.");

        if (failures.Length > 0)
        {
            ProjetMogusPlugin.Logger.LogError("Surprise : attributions en échec :" + failures);
        }
    }

    // --- Introduction : chacun seul ---------------------------------------------------------------

    // Avant le jeu, qui montre l'équipe reçue : la liste de tous les imposteurs devient le joueur
    // seul. Le préfixe de MiraAPI sur la même méthode ne touche que les rôles de mod.
    [HarmonyPrefix]
    [HarmonyPriority(Priority.High)]
    [HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginImpostor))]
    public static void BeforeBeginImpostor(ref Il2CppSystem.Collections.Generic.List<PlayerControl> yourTeam)
    {
        try
        {
            if (!IsOn()) return;

            var local = PlayerControl.LocalPlayer;
            if (local == null) return;

            var before = yourTeam != null ? yourTeam.Count : 0;
            var alone = new Il2CppSystem.Collections.Generic.List<PlayerControl>();
            alone.Add(local);
            yourTeam = alone;

            ProjetMogusPlugin.Logger.LogInfo(
                $"Surprise : introduction, {before} imposteur(s) dans l'équipe du jeu, réduite à ce joueur seul : personne ne voit les autres comme imposteurs.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Surprise : introduction laissée au jeu, les autres imposteurs y sont montrés : {exception}");
        }
    }

    // --- Pseudos : seul le sien est rouge ---------------------------------------------------------

    // En premier : le préfixe de MiraAPI sur la même méthode laisse le jeu colorer en rouge un
    // imposteur vu par un imposteur ; en répondant ici, ni lui ni le jeu ne passent.
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    [HarmonyPatch(typeof(PlayerNameColor), nameof(PlayerNameColor.Get), typeof(RoleBehaviour))]
    public static bool BeforeNameColor(RoleBehaviour otherPlayerRole, ref Color __result)
    {
        if (_nameFailed) return true;

        try
        {
            if (otherPlayerRole == null || !(_active || IsOn())) return true;

            var local = PlayerControl.LocalPlayer;
            var owner = otherPlayerRole.Player;
            if (local == null || owner == null) return true;

            __result = SurpriseRules.ShownAsImpostor(owner.PlayerId == local.PlayerId) ? otherPlayerRole.NameColor : Color.white;
            return false;
        }
        catch (Exception exception)
        {
            _nameFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Surprise : couleur des pseudos laissée au jeu pour cette partie, les autres imposteurs sont en rouge : {exception}");
            return true;
        }
    }

    // --- Bouton Tuer : tout le monde est une cible ------------------------------------------------

    // Après le jeu, qui refuse un autre imposteur. Appelé à chaque image pour chaque joueur
    // autour de l'imposteur local : le réglage n'est pas relu ici.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ImpostorRole), nameof(ImpostorRole.IsValidTarget))]
    public static void AfterIsValidTarget(ImpostorRole __instance, NetworkedPlayerInfo target, ref bool __result)
    {
        if (!_active || _targetFailed) return;

        try
        {
            var self = __instance.Player;
            var body = target != null ? target.Object : null;
            if (self == null || target == null || body == null || target.Role == null)
            {
                __result = false;
                return;
            }

            __result = SurpriseRules.CanTarget(
                target.PlayerId == self.PlayerId, !target.IsDead, !target.Disconnected, body.inVent, body.inMovingPlat);
        }
        catch (Exception exception)
        {
            _targetFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Surprise : cibles du bouton Tuer laissées au jeu pour cette partie, plus personne ne peut être visé : {exception}");
        }
    }

    // --- Suivi : réglage relu, vivants comptés par l'hôte -----------------------------------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _roundStarted = false;
        _endAnnounced = false;
        _blockLogged = false;
        _checkFailed = false;
        _targetFailed = false;
        _nameFailed = false;
        _blockFailed = false;
        _readFailed = false;
        SurpriseGameOver.WinnerIds.Clear();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (Time.time < _nextCheck) return;

        _nextCheck = Time.time + CheckInterval;
        var was = _active;
        var inGame = ShipStatus.Instance != null;

        // Hors partie (salon, écran de fin) : la manche de la partie finie est oubliée tout de suite.
        // Gardé jusqu'au départ de la carte suivante, « manche commencée » valait encore pendant sa
        // première image, avant l'introduction (revue du 26 décembre 2026).
        if (!inGame)
        {
            _roundStarted = false;
            _endAnnounced = false;
        }

        _active = inGame && IsOn();
        if (!_active) return;

        if (!was)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                "Surprise : réglage en marche pour cette partie ; chez ce joueur, tout joueur vivant est une cible du bouton Tuer et seul son propre pseudo est rouge.");
        }

        if (_checkFailed) return;

        try
        {
            CheckEnd();
        }
        catch (Exception exception)
        {
            _checkFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Surprise : suivi des survivants abandonné pour cette partie, elle ne s'arrêtera pas d'elle-même : {exception}");
        }
    }

    // Hôte seul, hors introduction, réunion et élimination : un vivant ou moins, la partie s'arrête.
    private static void CheckEnd()
    {
        if (_endAnnounced || !_roundStarted) return;
        if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost || AmongUsClient.Instance.IsGameOver) return;
        if (MeetingHud.Instance != null || ExileController.Instance != null || IntroScreen.IsShowing) return;

        var alive = 0;
        NetworkedPlayerInfo? last = null;
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            var data = player != null ? player.Data : null;
            if (data == null || data.IsDead || data.Disconnected) continue;

            alive++;
            last = data;
        }

        var outcome = SurpriseRules.Outcome(alive);
        if (outcome == SurpriseOutcome.Continues) return;

        _endAnnounced = true;
        var survivor = outcome == SurpriseOutcome.LastSurvivor && last != null;
        ProjetMogusPlugin.Logger.LogInfo(survivor
            ? $"Surprise : hôte, il ne reste que {last!.PlayerName} en vie ; il gagne, annonce de la fin de partie."
            : "Surprise : hôte, il ne reste aucun joueur en vie ; personne ne gagne, annonce de la fin de partie.");
        CustomGameOver.Trigger<SurpriseGameOver>(survivor ? new[] { last! } : Array.Empty<NetworkedPlayerInfo>());
    }

    // --- Écran de fin : le gagnant annoncé --------------------------------------------------------

    // En tout dernier, après MiraAPI qui dresse la liste des gagnants d'après le rôle de chacun :
    // pour cette fin que le jeu ne connaît pas, elle est vide ou fausse.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd(EndGameResult endGameResult)
    {
        try
        {
            if (endGameResult == null || endGameResult.GameOverReason != CustomGameOver.GameOverReason<SurpriseGameOver>()) return;

            var winners = EndGameResult.CachedWinners;
            var before = winners.Count;
            winners.Clear();
            var names = new List<string>();
            foreach (var id in SurpriseGameOver.WinnerIds)
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
                if (info == null) continue;

                winners.Add(new CachedPlayerData(info));
                names.Add(info.PlayerName);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Surprise : écran de fin, gagnants ({before} d'après les rôles) fixés à : " +
                (names.Count > 0 ? string.Join(", ", names) : "personne") + ".");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Surprise : liste des gagnants non corrigée : {exception}");
        }
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Hôte : la première manche commence (fin de l'introduction), on peut compter les vivants.
        [RegisterEvent]
        public static void OnRoundStart(RoundStartEvent e)
        {
            if (e.TriggeredByIntro) _roundStarted = true;
        }

        // Hôte : le jeu redemande la fin de partie à chaque image tant que sa condition tient
        // (aucun équipier). Tout est retenu, sauf la fin du mode et le bouton « Fin » de test.
        [RegisterEvent]
        public static void OnBeforeGameEnd(BeforeGameEndEvent e)
        {
            if (_blockFailed) return;

            try
            {
                if (!(_active || IsOn())) return;

                var ours = e.Reason == CustomGameOver.GameOverReason<SurpriseGameOver>();
                if (SurpriseRules.LetsGameEnd(ours, EndGameButton.Ending)) return;

                e.Cancel();
                if (_blockLogged) return;

                _blockLogged = true;
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Surprise : fin de partie du jeu retenue ({e.Reason}) : tout le monde est imposteur, seule la règle du dernier survivant arrête la partie. Dit une fois par partie.");
            }
            catch (Exception exception)
            {
                _blockFailed = true;
                ProjetMogusPlugin.Logger.LogError($"Surprise : fins de partie du jeu plus retenues pour cette partie : {exception}");
            }
        }
    }
}
