using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Jester;

/// <summary>
/// Ce que le Bouffon change dans le jeu : sa victoire quand il est éliminé par vote, la liste
/// des gagnants de l'écran de fin, le bouton d'urgence verrouillé et la vision des imposteurs
/// (selon ses réglages).
/// </summary>
[HarmonyPatch]
public static class JesterPatches
{
    // --- Qui est, ou était, le Bouffon -------------------------------------------------------

    // Tenu chez chaque joueur : un Bouffon éliminé n'a plus qu'un rôle de fantôme, et le jeu ne
    // dit pas de façon fiable quel rôle de mod il avait de son vivant (constaté en jeu).
    private static readonly HashSet<byte> Jesters = new();

    /// <summary>Vrai si ce joueur est le Bouffon de la partie en cours, vivant ou mort.</summary>
    public static bool IsOrWasJester(byte playerId) => Jesters.Contains(playerId);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    public static void AfterSetRole(PlayerControl targetPlayer, RoleTypes roleType)
    {
        try
        {
            if (targetPlayer == null) return;

            var id = targetPlayer.PlayerId;
            var isJester = roleType == RoleId.GetType<JesterRole>();
            if (JesterRules.IsOrWasJester(Jesters.Contains(id), isJester, RoleManager.IsGhostRole(roleType)))
            {
                if (Jesters.Add(id))
                {
                    ProjetMogusPlugin.Logger.LogInfo($"Bouffon : le joueur {id} reçoit le rôle ; retenu pour la fin de partie.");
                }
            }
            else
            {
                Jesters.Remove(id);
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouffon : suivi du rôle impossible : {exception}");
        }
    }

    // --- Victoire : éliminé par vote ---------------------------------------------------------

    // Avant : une fois éliminé, le joueur n'a plus qu'un rôle de fantôme.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Exiled))]
    public static void BeforeExiled(PlayerControl __instance, out bool __state)
    {
        __state = false;
        try
        {
            // Une mort par devinette du Devin passe par la même fonction du jeu : ce n'est pas
            // une élimination par vote, le Bouffon n'y gagne rien.
            __state = JesterRole.Is(__instance.Data) && !Guesser.GuesserMeeting.Killing;
            if (__state) Jesters.Add(__instance.PlayerId);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouffon : rôle du joueur éliminé illisible : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Exiled))]
    public static void AfterExiled(PlayerControl __instance, bool __state)
    {
        if (!__state) return;

        try
        {
            var name = __instance.Data != null ? __instance.Data.PlayerName : "?";
            var host = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouffon : {name} est éliminé par vote, il gagne seul. " +
                (host ? "Hôte : annonce de la fin de partie." : "L'hôte annonce la fin de partie."));

            // L'hôte annonce ; les autres retiennent la victoire, au cas où l'hôte tomberait à cet instant.
            var winner = __instance.Data!;
            PendingWin.Note($"le Bouffon {name} a été éliminé par vote", () => CustomGameOver.Trigger<JesterGameOver>(new[] { winner }));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouffon : victoire non déclenchée : {exception}");
        }
    }

    // En tout dernier, après MiraAPI qui dresse lui-même la liste des gagnants d'après le rôle
    // de chacun : le Bouffon éliminé n'a plus qu'un rôle de fantôme et n'y figure pas.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd(EndGameResult endGameResult)
    {
        try
        {
            if (endGameResult == null || endGameResult.GameOverReason != CustomGameOver.GameOverReason<JesterGameOver>()) return;

            var winners = EndGameResult.CachedWinners;
            var before = winners.Count;
            winners.Clear();
            var names = new System.Collections.Generic.List<string>();
            foreach (var id in JesterGameOver.WinnerIds)
            {
                var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
                if (info == null) continue;

                // Montré debout sur l'écran de fin, pas en fantôme : il a gagné en étant éliminé.
                var data = new CachedPlayerData(info) { IsDead = false };
                winners.Add(data);
                names.Add(info.PlayerName);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouffon : écran de fin, gagnants remplacés ({before} d'après les rôles) par : " +
                (names.Count > 0 ? string.Join(", ", names) : "personne (gagnant introuvable)") + ".");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouffon : liste des gagnants non corrigée : {exception}");
        }
    }

    // --- Tâches ------------------------------------------------------------------------------

    private static bool _taskLockLogged;

    // Après le jeu : le Bouffon ne peut pas faire de tâches (demande de l'utilisateur, et règle
    // de Better Other Roles : « ses tâches sont fausses »). Il garde les consoles ouvertes aux
    // imposteurs, c'est-à-dire la réparation des sabotages.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    public static void AfterConsoleCanUse(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (!couldUse && !canUse) return;
        if (JesterRules.CanUseConsole(JesterRole.Is(pc), __instance.AllowImpostor)) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;

        if (!_taskLockLogged)
        {
            _taskLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                "Bouffon : consoles de tâche inutilisables pour lui (il ne fait pas de tâches) ; les réparations de sabotage restent possibles.");
        }
    }

    // --- Bouton d'urgence --------------------------------------------------------------------

    private static bool _meetingLockLogged;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(EmergencyMinigame), nameof(EmergencyMinigame.Update))]
    public static void AfterEmergencyUpdate(EmergencyMinigame __instance)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return;

        var isJester = JesterRole.Is(local.Data);
        if (JesterRules.CanCallMeeting(isJester, OptionGroupSingleton<JesterOptions>.Instance.CanCallMeeting))
        {
            _meetingLockLogged = false;
            return;
        }

        // Même affichage que le jeu quand le bouton est indisponible : couvercle fermé et message.
        __instance.state = 1;
        __instance.ButtonActive = false;
        __instance.StatusText.text = Texts.Get(TextKeys.JesterNoMeeting);
        __instance.NumberText.text = string.Empty;
        __instance.ClosedLid.gameObject.SetActive(true);
        __instance.OpenLid.gameObject.SetActive(false);

        if (!_meetingLockLogged)
        {
            _meetingLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo("Bouffon : bouton d'urgence verrouillé (réglage « peut appeler une réunion d'urgence » coupé).");
        }
    }

    // --- Vision ------------------------------------------------------------------------------

    private static bool _visionLogged;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    public static void AfterLightRadius(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (player == null || player.IsDead || !JesterRole.Is(player)) return;

        var impostorVision = OptionGroupSingleton<JesterOptions>.Instance.ImpostorVision;
        var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
        if (!impostorVision || options == null) return;

        var before = __result;
        __result = JesterRules.LightRadius(true, true, before, __instance.MaxLightRadius, options.GetFloat(FloatOptionNames.ImpostorLightMod));

        if (!_visionLogged)
        {
            _visionLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Bouffon : vision des imposteurs (réglage actif), rayon {before:0.00} -> {__result:0.00}.");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _visionLogged = false;
        _meetingLockLogged = false;
        _taskLockLogged = false;
        JesterGameOver.WinnerIds.Clear();
    }
}
