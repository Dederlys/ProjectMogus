using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Medic;

/// <summary>
/// Médecin : équipier qui pose un bouclier sur un joueur, une fois par partie. Le bouclier
/// annule les tentatives de meurtre contre ce joueur. Quand il signale un corps, le Médecin
/// apprend depuis combien de temps la victime est morte. Voir <see cref="MedicShieldButton"/>,
/// <see cref="MedicShield"/> (état du bouclier, partagé entre tous les joueurs) et
/// <see cref="MedicRules"/>.
/// </summary>
public class MedicRole : CrewmateRole, ICustomRole
{
    // Vert d'eau de Better Other Roles pour le rôle, bleu clair pour le bouclier.
    public static readonly Color Color = new Color32(126, 251, 194, 255);
    public static readonly Color ShieldColor = new Color32(0, 221, 255, 255);

    public string RoleNameLocale => TextKeys.RoleMedic;
    public string RoleDescriptionLocale => TextKeys.RoleMedicIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleMedicMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleMedicTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleMedicWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Medic,
    };

    /// <summary>Vrai si ce joueur est le Médecin (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<MedicRole>();
}
