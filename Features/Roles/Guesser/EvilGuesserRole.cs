using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Devin maléfique : imposteur qui, en réunion, annonce le rôle d'un joueur. Juste, la cible
/// meurt sur-le-champ ; faux, c'est lui qui meurt. Le nombre de tirs est limité pour la
/// partie. Voir <see cref="GuesserMeeting"/> (boutons en réunion, tir, mort),
/// <see cref="GuessRoleMenu"/> (fenêtre de choix du rôle) et <see cref="GuesserRules"/>.
/// </summary>
public class EvilGuesserRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleEvilGuesser;
    public string RoleDescriptionLocale => TextKeys.RoleEvilGuesserIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleEvilGuesserMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleEvilGuesserTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleEvilGuesserWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.EvilGuesser,
    };

    /// <summary>Vrai si ce joueur est le Devin maléfique (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<EvilGuesserRole>();
}
