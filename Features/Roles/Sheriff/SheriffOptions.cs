using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Sheriff;

/// <summary>
/// Réglages du Shérif, affichés par MiraAPI avec le rôle. Mêmes bornes que dans Better Other
/// Roles (délai de 10 à 60 s par pas de 2,5, 30 s par défaut ; neutres épargnés par défaut).
/// </summary>
public class SheriffOptions : AbstractOptionGroup<SheriffRole>
{
    public override string GroupName => TextKeys.RoleSheriff;

    [ModdedNumberOption(TextKeys.SheriffCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedToggleOption(TextKeys.SheriffCanKillNeutrals)]
    public bool CanKillNeutrals { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;
}
