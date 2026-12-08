using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Engineer;

/// <summary>
/// Ingénieur : équipier qui emprunte les évents et répare les sabotages à distance, un nombre
/// limité de fois. Voir <see cref="EngineerRepairButton"/>, <see cref="EngineerPatches"/>
/// (évents surlignés pour les imposteurs) et <see cref="EngineerRules"/>.
/// </summary>
/// <remarks>
/// Le jeu de base a lui aussi un rôle « Ingénieur » (évents seulement). Celui-ci est le rôle
/// de Better Other Roles ; les deux peuvent coexister dans l'onglet Rôles.
/// </remarks>
public class ModEngineerRole : CrewmateRole, ICustomRole
{
    // Bleu de Better Other Roles.
    public static readonly Color Color = new Color32(0, 40, 245, 255);

    public string RoleNameLocale => TextKeys.RoleEngineer;
    public string RoleDescriptionLocale => TextKeys.RoleEngineerIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleEngineerMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleEngineerTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleEngineerWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    // Un seul Ingénieur par partie ; il peut toujours emprunter les évents.
    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Engineer,
        CanUseVent = true,
    };

    /// <summary>Vrai si ce joueur est l'Ingénieur (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<ModEngineerRole>();
}
