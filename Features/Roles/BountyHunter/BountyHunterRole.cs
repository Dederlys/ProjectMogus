using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.BountyHunter;

/// <summary>
/// Chasseur de primes : imposteur à qui une cible, la « prime », est désignée et change
/// régulièrement. Tuer la prime raccourcit fortement son délai de meurtre ; tuer quelqu'un
/// d'autre l'allonge. Il n'a pas de bouton en plus : tout est dans <see cref="BountyTracker"/>
/// (choix de la prime, affichage, flèche, délais) et <see cref="BountyRules"/>.
/// </summary>
public class BountyHunterRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleBountyHunter;
    public string RoleDescriptionLocale => TextKeys.RoleBountyHunterIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleBountyHunterMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleBountyHunterTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleBountyHunterWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.BountyHunter,
    };

    /// <summary>Vrai si ce joueur est le Chasseur de primes (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<BountyHunterRole>();
}
