using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Swapper;

/// <summary>
/// Échangeur : équipier qui, en réunion, coche deux joueurs ; au décompte, les votes reçus par
/// l'un vont à l'autre. Voir <see cref="SwapperState"/> et <see cref="SwapperRules"/>.
/// </summary>
public class SwapperRole : CrewmateRole, ICustomRole
{
    // Bordeaux de Better Other Roles.
    public static readonly Color Color = new Color32(134, 55, 86, 255);

    public string RoleNameLocale => TextKeys.RoleSwapper;
    public string RoleDescriptionLocale => TextKeys.RoleSwapperIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleSwapperMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleSwapperTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleSwapperWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Crewmate;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Swapper,
    };

    /// <summary>Vrai si ce joueur est l'Échangeur (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<SwapperRole>();
}

/// <summary>
/// Réglages de l'Échangeur, avec les bornes et valeurs par défaut de Better Other Roles : pas
/// de réunion d'urgence, peut s'échanger lui-même, un échange au départ, un de plus toutes les
/// deux tâches finies.
/// </summary>
public class SwapperOptions : AbstractOptionGroup<SwapperRole>
{
    public override string GroupName => TextKeys.RoleSwapper;

    [ModdedToggleOption(TextKeys.SwapperCanCallMeeting)]
    public bool CanCallMeeting { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.SwapperOnlyOthers)]
    public bool OnlySwapOthers { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedNumberOption(TextKeys.SwapperInitialCharges, 0, 5)]
    public float InitialCharges { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedNumberOption(TextKeys.SwapperTasksPerCharge, 1, 10)]
    public float TasksPerCharge { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;
}
