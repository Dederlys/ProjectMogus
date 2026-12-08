using System.Runtime.CompilerServices;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Features.Maps.Layout;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Maps.Settings;

/// <summary>
/// Modifications de The Fungle elle-même : jumelles du poste de guet affaiblies (décisions de
/// l'utilisateur du 4 décembre 2026, voir Layout/FungleBinoculars). Écrit à la main :
/// outils/generer-cartes.ps1 ne régénère que FungleSettings.cs. Chaque point a son réglage,
/// actif par défaut à la demande de l'utilisateur.
/// </summary>
public sealed partial class FungleSettings
{
    /// <summary>Un seul joueur à la fois aux jumelles.</summary>
    [ModdedToggleOption(TextKeys.FungleBinocularsOneAtATime)]
    public bool BinocularsOneAtATime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    /// <summary>Décompte avant d'éjecter l'occupant quand un autre joueur réclame les jumelles (0 = pas d'éjection).</summary>
    [ModdedNumberOption(TextKeys.FungleBinocularsEjectDelay, 0, 30, 1, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(BinocularsOneAtATime))]
    public float BinocularsEjectDelay { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 5f;

    /// <summary>Délai donné au seul joueur éjecté avant de pouvoir reprendre les jumelles.</summary>
    [ModdedNumberOption(TextKeys.FungleBinocularsEjectCooldown, 0, 60, 5, MiraNumberSuffixes.Seconds)]
    [ModdedOptionVisibility(nameof(BinocularsOneAtATime))]
    public float BinocularsEjectCooldown { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 20f;

    /// <summary>La vue des jumelles est la même pour tous : on les reprend où le précédent les a laissées.</summary>
    [ModdedToggleOption(TextKeys.FungleBinocularsSharedView)]
    public bool BinocularsSharedView { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    /// <summary>Qui voit le reflet des jumelles quand il est dans leur cadran.</summary>
    [ModdedEnumOption<GlintAudience>(
        TextKeys.FungleBinocularsGlint,
        new[] { TextKeys.FungleBinocularsGlintNobody, TextKeys.FungleBinocularsGlintImpostors, TextKeys.FungleBinocularsGlintImpostorsAndNeutrals, TextKeys.FungleBinocularsGlintEveryone })]
    public GlintAudience BinocularsGlint { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = GlintAudience.Everyone;

    /// <summary>Temps à passer dans le cadran avant de voir le reflet (demande de l'utilisateur du 7 décembre 2026).</summary>
    [ModdedNumberOption(TextKeys.FungleBinocularsGlintDelay, 0, 10, 0.5f, MiraNumberSuffixes.Seconds)]
    public float BinocularsGlintDelay { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2f;
}
