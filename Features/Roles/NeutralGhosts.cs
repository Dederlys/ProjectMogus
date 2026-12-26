using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameEnd;
using MiraAPI.Roles;
using ProjetMogus.Features.Roles.Arsonist;
using ProjetMogus.Features.Roles.Jester;
using ProjetMogus.Features.Roles.Lovers;
using ProjetMogus.Features.Roles.Vulture;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Ce qui arrive à un neutre mort (Bouffon, Pyromane, Vautour, et tout rôle neutre à venir).
/// À sa mort le jeu lui donne le rôle de fantôme d'équipier : ses tâches entreraient dans le
/// décompte de l'équipage (qui ne pourrait plus gagner aux tâches sans lui), il pourrait les
/// faire, et il figurerait parmi les gagnants quand l'équipage gagne. Ici, chez chaque joueur :
/// ses tâches sortent du décompte, les consoles de tâche lui restent fermées, et il est retiré
/// de la liste des gagnants. Les décisions suivent <see cref="NeutralGhostRules"/>.
/// </summary>
[HarmonyPatch]
public static class NeutralGhosts
{
    private static bool _consoleLockLogged;

    /// <summary>Vrai si ce joueur avait un rôle neutre du mod de son vivant (ou l'a encore).</summary>
    public static bool WasNeutral(byte playerId) =>
        RoleMemory.TryGet(playerId, out var roleType)
        && CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null
        && custom.Team == ModdedRoleTeams.Custom;

    /// <summary>
    /// Vrai si ce joueur, une fois mort, n'a plus de camp : neutre de son vivant, ou victime du
    /// Voleur (qui lui a pris son rôle et son camp).
    /// </summary>
    public static bool HasNoTeam(byte playerId) =>
        NeutralGhostRules.HasNoTeam(WasNeutral(playerId), Thief.ThiefState.WasRobbed(playerId));

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart() => _consoleLockLogged = false;

    // Le neutre reçoit son rôle de fantôme : ce rôle-là, chez ce joueur-là, ne compte plus ses
    // tâches (chaque joueur a son propre exemplaire du rôle, les autres fantômes ne changent pas).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    public static void AfterSetRole(PlayerControl targetPlayer, RoleTypes roleType)
    {
        try
        {
            if (targetPlayer == null || targetPlayer.Data == null) return;
            if (!NeutralGhostRules.LosesTasks(RoleManager.IsGhostRole(roleType), HasNoTeam(targetPlayer.PlayerId))) return;

            var role = targetPlayer.Data.Role;
            if (role == null) return;

            role.TasksCountTowardProgress = false;
            var data = GameData.Instance;
            var before = data != null ? data.TotalTasks : 0;
            if (data != null) data.RecomputeTaskCounts();
            ProjetMogusPlugin.Logger.LogInfo(
                $"Mort sans camp (neutre, ou rôle pris par le Voleur) : {targetPlayer.Data.PlayerName} devient fantôme ; ses tâches ne comptent pas pour l'équipage " +
                $"(tâches à faire par l'équipage : {before} -> {(data != null ? data.TotalTasks : 0)}).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Neutre mort : tâches non retirées du décompte : {exception}");
        }
    }

    // Un neutre mort ne fait pas de tâches. Les consoles de sabotage ne sont pas touchées ici :
    // le jeu les refuse déjà à tout fantôme.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
    public static void AfterConsoleCanUse(Console __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (!couldUse && !canUse) return;
        if (pc == null || !pc.IsDead) return;
        if (NeutralGhostRules.CanUseConsole(HasNoTeam(pc.PlayerId), __instance.AllowImpostor)) return;

        canUse = false;
        couldUse = false;
        __result = float.MaxValue;

        if (!_consoleLockLogged)
        {
            _consoleLockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Mort sans camp : consoles de tâche fermées au fantôme de {pc.PlayerName} (un neutre mort ou un joueur volé ne fait pas de tâches) ; les consoles de sabotage sont laissées au jeu, qui les refuse à tout fantôme.");
        }
    }

    // En tout dernier, après MiraAPI qui dresse la liste des gagnants d'après le rôle de chacun :
    // le fantôme d'équipier d'un neutre mort y figure quand l'équipage gagne.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd(EndGameResult endGameResult)
    {
        try
        {
            if (endGameResult == null || GameData.Instance == null) return;

            var reason = endGameResult.GameOverReason;
            var modGameOver = reason == CustomGameOver.GameOverReason<JesterGameOver>()
                || reason == CustomGameOver.GameOverReason<ArsonistGameOver>()
                || reason == CustomGameOver.GameOverReason<VultureGameOver>()
                || reason == CustomGameOver.GameOverReason<LoversGameOver>();

            // L'écran de fin ne connaît les gagnants que par leur pseudo.
            var losers = new HashSet<string>();
            foreach (var info in GameData.Instance.AllPlayers)
            {
                if (info == null) continue;
                if (!NeutralGhostRules.KeepsWin(HasNoTeam(info.PlayerId), info.IsDead, modGameOver)) losers.Add(info.PlayerName);
            }

            if (losers.Count == 0) return;

            var winners = EndGameResult.CachedWinners;
            for (var index = winners.Count - 1; index >= 0; index--)
            {
                var name = winners[index].PlayerName;
                if (!losers.Contains(name)) continue;

                winners.RemoveAt(index);
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Mort sans camp : {name} était neutre, ou le Voleur lui a pris son rôle, et il est mort ; retiré des gagnants (fin de partie : {reason}).");
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Neutre mort : liste des gagnants non corrigée : {exception}");
        }
    }
}
