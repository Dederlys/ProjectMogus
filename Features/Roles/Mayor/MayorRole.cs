using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Mayor;

/// <summary>
/// Maire : équipier dont le vote compte double, et se voit (deux icônes de vote à son nom
/// dans les résultats). Voir <see cref="MayorVoteEvents"/> et <see cref="MayorVoteRule"/>.
/// </summary>
/// <remarks>
/// Première étape du rôle : le vote double seul. Les options de Better Other Roles (réunion à
/// distance, choix du vote simple, couleurs des votes) viendront ensuite, voir PLAN.md.
/// </remarks>
public class MayorRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(32, 77, 66, 255);

    public string RoleNameLocale => TextKeys.RoleMayor;
    public string RoleDescriptionLocale => TextKeys.RoleMayorIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleMayorMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleMayorTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleMayorWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    // Un seul Maire par partie, comme dans Better Other Roles.
    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Mayor,
    };

    /// <summary>Vrai si ce joueur est le Maire (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<MayorRole>();
}
