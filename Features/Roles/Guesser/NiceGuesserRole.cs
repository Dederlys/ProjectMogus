using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Devin gentil : équipier qui, en réunion, annonce le rôle d'un joueur vivant, coéquipiers
/// compris. Juste, la cible meurt sur-le-champ ; faux, c'est lui qui meurt. Mêmes boutons et même
/// fenêtre que le Devin maléfique, mêmes réglages communs (voir <see cref="GuesserOptions"/>), et
/// son propre nombre de tirs (<see cref="NiceGuesserOptions"/>). Voir <see cref="GuesserMeeting"/>
/// et <see cref="GuesserRules"/>.
/// </summary>
public class NiceGuesserRole : CrewmateRole, ICustomRole
{
    // Jaune, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 255, 0, 255);

    public string RoleNameLocale => TextKeys.RoleNiceGuesser;
    public string RoleDescriptionLocale => TextKeys.RoleNiceGuesserIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleNiceGuesserMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleNiceGuesserTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleNiceGuesserWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.NiceGuesser,
    };

    /// <summary>Vrai si ce joueur est le Devin gentil.</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<NiceGuesserRole>();
}

/// <summary>
/// Réglage propre au Devin gentil : son nombre de tirs pour la partie (2 par défaut, comme le
/// Devin maléfique). Les autres réglages sont ceux du Devin maléfique, <see cref="GuesserOptions"/>.
/// </summary>
public class NiceGuesserOptions : AbstractOptionGroup<NiceGuesserRole>
{
    public override string GroupName => TextKeys.RoleNiceGuesser;

    // 0 s'affiche « ∞ » : devinettes sans limite, comme pour le Devin maléfique.
    [ModdedNumberOption(TextKeys.NiceGuesserShots, 0, 15, 1, MiraAPI.Utilities.MiraNumberSuffixes.None, zeroInfinity: true)]
    public float Shots { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;
}
