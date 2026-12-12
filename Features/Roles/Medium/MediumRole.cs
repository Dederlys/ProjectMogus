using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Medium;

/// <summary>
/// Médium : équipier qui voit, après chaque réunion, l'âme des joueurs morts pendant la manche
/// précédente, et qui peut les interroger pour un indice. Voir <see cref="MediumAskButton"/>,
/// <see cref="MediumState"/> et <see cref="MediumRules"/>.
/// </summary>
public class MediumRole : CrewmateRole, ICustomRole
{
    public static readonly Color Color = new Color32(98, 170, 160, 255);

    public string RoleNameLocale => TextKeys.RoleMedium;
    public string RoleDescriptionLocale => TextKeys.RoleMediumIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleMediumMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleMediumTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleMediumWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Medium,
    };

    /// <summary>Vrai si ce joueur est le Médium (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<MediumRole>();
}

/// <summary>
/// Réglages du Médium. Délai, durée, « une seule question par âme » et information en plus :
/// bornes et valeurs par défaut de Better Other Roles. L'indice sur la couleur et la chance
/// d'une blague sont des réglages demandés par l'utilisateur.
/// </summary>
public class MediumOptions : AbstractOptionGroup<MediumRole>
{
    public override string GroupName => TextKeys.RoleMedium;

    [ModdedNumberOption(TextKeys.MediumCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.MediumDuration, 0, 10, 0.5f, MiraNumberSuffixes.Seconds)]
    public float Duration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;


    [ModdedToggleOption(TextKeys.MediumOneQuestion)]
    public bool OneQuestionPerSoul { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.MediumColorHint)]
    public bool ColorHint { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedNumberOption(TextKeys.MediumJokeChance, 0, 50, 5, MiraNumberSuffixes.Percent)]
    public float JokeChance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 10;

    [ModdedNumberOption(TextKeys.MediumExtraChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float ExtraChance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;
}
