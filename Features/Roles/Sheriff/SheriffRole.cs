using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Sheriff;

/// <summary>
/// Shérif : équipier qui peut tirer sur un joueur. Un imposteur meurt ; s'il vise un innocent,
/// c'est le Shérif qui meurt (voir <see cref="SheriffShot"/> et <see cref="SheriffShootButton"/>).
/// </summary>
/// <remarks>
/// MiraAPI enregistre seul les rôles de l'assembly et crée leurs réglages « nombre » et
/// « chance » dans son onglet Rôles ; ils valent 0 par défaut : le rôle n'apparaît que si
/// l'hôte le règle. Les textes sont des clés de traduction, redéfinies ici une à une pour
/// que les tests de traduction les voient (voir docs/miraapi-roles.md).
/// </remarks>
public class SheriffRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(248, 205, 70, 255);

    public string RoleNameLocale => TextKeys.RoleSheriff;
    public string RoleDescriptionLocale => TextKeys.RoleSheriffIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleSheriffMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleSheriffTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleSheriffWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    // Un seul Shérif par partie, comme dans Better Other Roles.
    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Sheriff,
    };
}
