using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Réglages du Ninja, avec les valeurs par défaut de Better Other Roles : marquage toutes les
/// 30 s (premier marquage compris), trace de 5 s qui vire au vert en 2 s, invisibilité de 3 s.
/// </summary>
public class NinjaOptions : AbstractOptionGroup<NinjaRole>
{
    public override string GroupName => TextKeys.RoleNinja;

    [ModdedNumberOption(TextKeys.NinjaMarkCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float MarkCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedNumberOption(TextKeys.NinjaFirstMarkCooldown, 10, 60, 2.5f, MiraNumberSuffixes.Seconds)]
    public float FirstMarkCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 30;

    [ModdedToggleOption(TextKeys.NinjaArrowToMarked)]
    public bool ArrowToMarked { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedNumberOption(TextKeys.NinjaTraceDuration, 1, 20, 1, MiraNumberSuffixes.Seconds)]
    public float TraceDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5;

    [ModdedNumberOption(TextKeys.NinjaTraceColorFade, 0, 20, 1, MiraNumberSuffixes.Seconds)]
    public float TraceColorFade { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedNumberOption(TextKeys.NinjaInvisibleTime, 0, 20, 1, MiraNumberSuffixes.Seconds)]
    public float InvisibleTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;
}
