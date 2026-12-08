using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.Roles;
using MiraAPI.Utilities;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Écrit dans le journal, chez l'hôte, le rôle donné à chaque joueur en début de partie.
/// Le tirage lui-même est fait par le mod (tirage par camp, Distribution/RoleDistributionPatches,
/// qui écrit le détail de ses étapes) ou, à défaut, par MiraAPI ; ce bloc dit ce que chacun a
/// finalement reçu, après l'outil de test, pour comprendre une partie après coup.
/// </summary>
[HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
public static class RoleJournal
{
    // En tout dernier : après le tirage de MiraAPI et après l'outil « rôle de l'hôte ».
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void AfterSelectRoles()
    {
        if (GameData.Instance == null) return;

        var log = new StringBuilder("Rôles attribués :\n");
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null) continue;
            log.Append($"  {info.PlayerName} : {NameOf(info.RoleType)} ({TeamOf(info.RoleType)})\n");
        }

        ProjetMogusPlugin.Logger.LogInfo(log.ToString().TrimEnd());
    }

    /// <summary>Nom lisible d'un rôle, du jeu ou du mod.</summary>
    public static string NameOf(RoleTypes roleType)
    {
        if (CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null) return custom.RoleName;

        var role = RoleManager.Instance != null ? RoleManager.Instance.GetRole(roleType) : null;
        return role != null ? Helpers.GetRoleName(role) : roleType.ToString();
    }

    private static string TeamOf(RoleTypes roleType)
    {
        if (CustomRoleManager.GetCustomRoleBehaviour(roleType, out var custom) && custom != null)
        {
            return custom.Team switch
            {
                ModdedRoleTeams.Impostor => "imposteur",
                ModdedRoleTeams.Custom => "neutre",
                _ => "équipier",
            };
        }

        return RoleManager.IsImpostorRole(roleType) ? "imposteur" : "équipier";
    }
}
