using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Roles;
using MiraAPI.Utilities;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Morphling;

/// <summary>
/// Morphling : imposteur qui prend un échantillon d'un joueur, puis son apparence (pseudo,
/// couleur, chapeau, visière, tenue, animal) pendant une durée réglée. Voir
/// <see cref="MorphlingButton"/>, <see cref="MorphlingState"/> et <see cref="MorphlingRules"/>.
/// </summary>
public class MorphlingRole : ImpostorRole, ICustomRole
{
    // Rouge des imposteurs, comme dans Better Other Roles.
    public static readonly Color Color = new Color32(255, 25, 25, 255);

    public string RoleNameLocale => TextKeys.RoleMorphling;
    public string RoleDescriptionLocale => TextKeys.RoleMorphlingIntro;
    public string RoleMedDescriptionLocale => TextKeys.RoleMorphlingMed;
    public string RoleLongDescriptionLocale => TextKeys.RoleMorphlingTab;
    public string RoleWikiDescriptionLocale => TextKeys.RoleMorphlingWiki;
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public System.Text.StringBuilder SetTabText() => RoleTab.Text(this);

    public Color RoleColor => Color;
    public ModdedRoleTeams Team => ModdedRoleTeams.Impostor;

    public CustomRoleConfiguration Configuration => new(this)
    {
        MaxRoleCount = 1,
        DefaultRoleCount = 0,
        DefaultChance = 0,
        Icon = MenuIcons.Morphling,
    };

    /// <summary>Vrai si ce joueur est le Morphling (vivant).</summary>
    public static bool Is(NetworkedPlayerInfo? player) =>
        player != null && player.RoleType == RoleId.GetType<MorphlingRole>();
}

/// <summary>
/// Réglages du Morphling, avec les bornes et valeurs par défaut de Better Other Roles : 30 s
/// de délai, 10 s d'apparence empruntée.
/// </summary>
public class MorphlingOptions : AbstractOptionGroup<MorphlingRole>
{
    public override string GroupName => TextKeys.RoleMorphling;

    [ModdedNumberOption(TextKeys.MorphlingCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.MorphlingDuration, 1, 30, 0.5f, MiraNumberSuffixes.Seconds)]
    public float Duration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 10;
}
