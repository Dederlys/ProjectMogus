using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Ninja : imposteur qui marque un joueur puis l'assassine à distance, en se téléportant sur
/// lui. Il garde le bouton Tuer du jeu. Voir <see cref="NinjaButton"/> (marquer, assassiner),
/// <see cref="NinjaEffects"/> (traces et invisibilité, vues de tous) et <see cref="NinjaRules"/>.
/// </summary>
public class NinjaRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleNinja;
    public string RoleDescriptionLocale => TextKeys.RoleNinjaIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleNinjaMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleNinjaTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleNinjaWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    // Un seul Ninja par partie, comme dans Better Other Roles.
    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Ninja,
    };

    /// <summary>Vrai si ce joueur est le Ninja (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<NinjaRole>();
}
