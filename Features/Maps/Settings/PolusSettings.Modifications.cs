using System.Runtime.CompilerServices;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Maps.Settings;

/// <summary>
/// Modifications de la carte Polus elle-même, reprises de Better Polus (voir
/// Layout/PolusLayout). Écrit à la main : outils/generer-cartes.ps1 ne régénère que
/// PolusSettings.cs. Chaque modification a son option, éteinte par défaut.
/// </summary>
public sealed partial class PolusSettings
{
    /// <summary>Durée du compte à rebours sismique dans le jeu de base.</summary>
    public const float VanillaSeismicCountdown = 60f;

    [ModdedToggleOption(TextKeys.PolusVitalsInLab)]
    public bool VitalsInLab { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.PolusSwapWifiAndNav)]
    public bool SwapWifiAndNav { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.PolusColdTempOutside)]
    public bool ColdTempOutside { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.PolusBetterVents)]
    public bool BetterVents { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    // 60 s = jeu de base : à cette valeur, rien n'est changé.
    [ModdedNumberOption(TextKeys.PolusSeismicCountdown, 15, 90, 5, MiraNumberSuffixes.Seconds)]
    public float SeismicCountdown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = VanillaSeismicCountdown;
}
