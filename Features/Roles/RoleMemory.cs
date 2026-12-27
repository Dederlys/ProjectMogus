using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Retient, chez chaque joueur, le dernier rôle « de vivant » de chacun. Un joueur mort n'a
/// plus qu'un rôle de fantôme, et le jeu ne dit pas de façon fiable quel rôle de mod il avait
/// (constaté en jeu avec le Bouffon) : c'est ici qu'on le retrouve, par exemple pour afficher
/// le rôle des morts en réunion.
/// </summary>
[HarmonyPatch]
public static class RoleMemory
{
    private static readonly Dictionary<byte, RoleTypes> AliveRoles = new();

    /// <summary>Dernier rôle de vivant reçu par ce joueur dans la partie en cours.</summary>
    public static bool TryGet(byte playerId, out RoleTypes roleType) => AliveRoles.TryGetValue(playerId, out roleType);

    /// <summary>Rôle de vivant de ce joueur : celui retenu ici, sinon son rôle actuel ; nul si le joueur est inconnu.</summary>
    public static RoleTypes? RoleOf(byte playerId)
    {
        if (AliveRoles.TryGetValue(playerId, out var roleType)) return roleType;

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.RoleType : null;
    }

    /// <summary>Nom affichable du rôle de vivant de ce joueur (« ? » si le joueur est inconnu).</summary>
    public static string RoleNameOf(byte playerId)
    {
        var roleType = RoleOf(playerId);
        if (!roleType.HasValue) return "?";

        return MiraAPI.Roles.CustomRoleManager.GetCustomRoleBehaviour(roleType.Value, out var custom) && custom != null
            ? custom.RoleName
            : RoleJournal.NameOf(roleType.Value);
    }

    /// <summary>Vrai si le rôle de vivant de ce joueur est un rôle d'imposteur (du jeu ou du mod).</summary>
    public static bool WasImpostor(byte playerId)
    {
        var roleType = RoleOf(playerId);
        if (!roleType.HasValue) return false;

        return MiraAPI.Roles.CustomRoleManager.GetCustomRoleBehaviour(roleType.Value, out var custom) && custom != null
            ? custom.Team == MiraAPI.Roles.ModdedRoleTeams.Impostor
            : RoleManager.IsImpostorRole(roleType.Value);
    }

    // Retour au salon : les rôles de la partie finie sont oubliés. Les numéros de joueur y sont
    // redistribués ; gardée, une entrée désignait un autre joueur jusqu'à ce qu'il reçoive son
    // rôle (un joueur parti pendant le chargement pouvait passer pour le Shérif d'avant et faire
    // promouvoir l'Adjoint ; revue du 26 décembre 2026). Le résumé de fin de partie est écrit
    // avant, à la fin de la partie.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    public static void AfterLobbyStart() => AliveRoles.Clear();

    // Chaque joueur reçoit un rôle en début de partie : l'entrée d'une partie précédente est
    // donc toujours remplacée avant de servir.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SetRole))]
    public static void AfterSetRole(PlayerControl targetPlayer, RoleTypes roleType)
    {
        if (targetPlayer == null || RoleManager.IsGhostRole(roleType)) return;

        AliveRoles[targetPlayer.PlayerId] = roleType;
        // Journal de partie (hôte seul, partie en cours) : Voleur, Adjoint promu, rôle rendu…
        Journal.GameJournal.RoleSet(targetPlayer.PlayerId, roleType);
    }
}
