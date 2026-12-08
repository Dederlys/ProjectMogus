using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Lighter;

/// <summary>
/// Éclaireur : équipier passif, sans bouton. Il voit plus loin que les autres quand les lumières
/// sont allumées et moins mal quand elles sont éteintes (ou coupées par le Farceur). Pas de lampe
/// torche, contrairement à Better Other Roles. Voir <see cref="LighterState"/> et <see cref="LighterRules"/>.
/// </summary>
public class LighterRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(238, 229, 190, 255);

    public string RoleNameLocale => TextKeys.RoleLighter;
    public string RoleDescriptionLocale => TextKeys.RoleLighterIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleLighterMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleLighterTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleLighterWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Lighter,
    };

    /// <summary>Vrai si ce joueur est l'Éclaireur.</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<LighterRole>();
}

/// <summary>Réglages de l'Éclaireur, avec les bornes et valeurs par défaut de Better Other Roles.</summary>
public class LighterOptions : AbstractOptionGroup<LighterRole>
{
    public override string GroupName => TextKeys.RoleLighter;

    [ModdedNumberOption(TextKeys.LighterVisionOn, 0.25f, 5, 0.25f, MiraNumberSuffixes.Multiplier, "0.00")]
    public float VisionLightsOn { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1.5f;

    [ModdedNumberOption(TextKeys.LighterVisionOff, 0.25f, 5, 0.25f, MiraNumberSuffixes.Multiplier, "0.00")]
    public float VisionLightsOff { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0.5f;
}
