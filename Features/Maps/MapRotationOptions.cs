using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Rotation des cartes : la carte est tirée au sort quand l'hôte lance la partie.
/// Les pourcentages sont des poids relatifs, ramenés à 100 au moment du tirage.
/// </summary>
/// <remarks>Les titres sont des clés de traduction (voir <see cref="TextKeys"/>).</remarks>
public class MapRotationOptions : AbstractOptionGroup
{
    private const float WeightMax = 100;
    private const float WeightStep = 5;

    public override string GroupName => TextKeys.Rotation;
    public override uint GroupPriority => 0;

    [ModdedToggleOption(TextKeys.RotationEnabled)]
    public bool Enabled { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.RotationAvoidRepeat)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public bool AvoidRepeat { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedNumberOption(TextKeys.RotationWeightSkeld, 0, WeightMax, WeightStep, MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float SkeldWeight { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;

    [ModdedNumberOption(TextKeys.RotationWeightMira, 0, WeightMax, WeightStep, MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float MiraWeight { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;

    [ModdedNumberOption(TextKeys.RotationWeightPolus, 0, WeightMax, WeightStep, MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float PolusWeight { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;

    [ModdedNumberOption(TextKeys.RotationWeightAirship, 0, WeightMax, WeightStep, MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float AirshipWeight { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;

    [ModdedNumberOption(TextKeys.RotationWeightFungle, 0, WeightMax, WeightStep, MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float FungleWeight { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20;

    // Somme des chances ci-dessus, tenue à jour par WeightTotal : affichée pour information,
    // sa ligne n'a pas de boutons. C'est une vraie option pour que MiraAPI la place dans la
    // liste et l'envoie aux autres joueurs comme les autres.
    [ModdedNumberOption(TextKeys.RotationTotalWeight, 0, WeightMax * 5, WeightStep, MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(Enabled))]
    public float TotalWeight { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 100;

    /// <summary>Vrai pour les options « Chances : carte » (celles qui ont un curseur).</summary>
    public static bool IsWeight(IModdedOption option) =>
        option.ParentGroup is MapRotationOptions
        && option.ConfigDefinition != null
        && option.ConfigDefinition.Key.EndsWith("Weight", System.StringComparison.Ordinal)
        && !IsTotal(option);

    /// <summary>Vrai pour l'option « Total des chances ».</summary>
    public static bool IsTotal(IModdedOption option) =>
        option.ParentGroup is MapRotationOptions
        && option.ConfigDefinition != null
        && option.ConfigDefinition.Key == nameof(TotalWeight);

    public (int MapId, float Weight)[] GetWeights()
    {
        return new[]
        {
            ((int)MapNames.Skeld, SkeldWeight),
            ((int)MapNames.MiraHQ, MiraWeight),
            ((int)MapNames.Polus, PolusWeight),
            ((int)MapNames.Airship, AirshipWeight),
            ((int)MapNames.Fungle, FungleWeight),
        };
    }
}
