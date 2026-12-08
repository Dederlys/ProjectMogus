using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Réglages du Pyromane, avec les bornes et valeurs par défaut de Better Other Roles : 12,5 s
/// entre deux arrosages, 12,5 s avant le premier, 1 s à rester près de la cible.
/// </summary>
public class ArsonistOptions : AbstractOptionGroup<ArsonistRole>
{
    public override string GroupName => TextKeys.RoleArsonist;

    [ModdedNumberOption(TextKeys.ArsonistCooldown, 2.5f, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float Cooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 12.5f;

    [ModdedNumberOption(TextKeys.ArsonistFirstCooldown, 2.5f, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float FirstCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 12.5f;

    [ModdedNumberOption(TextKeys.ArsonistDouseDuration, 0, 10, 1, MiraNumberSuffixes.Seconds)]
    public float DouseDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;
}
