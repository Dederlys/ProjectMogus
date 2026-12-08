using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.BountyHunter;

/// <summary>
/// Réglages du Chasseur de primes, avec les bornes et valeurs par défaut de Better Other
/// Roles : prime changée toutes les 60 s, 2,5 s de délai après avoir tué la prime, 15 s de
/// pénalité après un autre meurtre, flèche mise à jour toutes les 15 s.
/// </summary>
public class BountyHunterOptions : AbstractOptionGroup<BountyHunterRole>
{
    public override string GroupName => TextKeys.RoleBountyHunter;

    [ModdedNumberOption(TextKeys.BountyDuration, 10, 180, 10, MiraNumberSuffixes.Seconds)]
    public float BountyDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 60;

    [ModdedNumberOption(TextKeys.BountyKillCooldown, 0, 30, 2.5f, MiraNumberSuffixes.Seconds)]
    public float BountyKillCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2.5f;

    [ModdedNumberOption(TextKeys.BountyPunishment, 0, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Punishment { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15;

    [ModdedToggleOption(TextKeys.BountyShowArrow)]
    public bool ShowArrow { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedNumberOption(TextKeys.BountyArrowInterval, 2.5f, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(ShowArrow))]
    public float ArrowInterval { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15;
}
