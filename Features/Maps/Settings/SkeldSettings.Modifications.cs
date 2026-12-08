using System.Runtime.CompilerServices;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Maps.Settings;

/// <summary>
/// Modifications de la carte The Skeld elle-même (consoles ajoutées ou désactivées).
/// Écrit à la main et propre à cette carte : outils/generer-cartes.ps1 ne recopie que
/// SkeldSettings.cs vers les autres cartes. Chaque carte peut avoir son fichier
/// « &lt;Carte&gt;Settings.Modifications.cs » ; les options s'ajoutent au même groupe de réglages.
/// </summary>
public sealed partial class SkeldSettings
{
    /// <summary>La table d'administration ne peut plus être utilisée (voir Layout/SkeldAdminPatches).</summary>
    [ModdedToggleOption(TextKeys.SkeldAdminDisabled)]
    public bool AdminDisabled { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>Ajoute une console de signes vitaux en Communications (voir Layout/SkeldVitals).</summary>
    [ModdedToggleOption(TextKeys.SkeldVitalsInComms)]
    public bool VitalsInComms { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>
    /// Liens d'évents ajoutés : deux grands réseaux, gauche et droite, au lieu de six petits
    /// (voir Layout/SkeldVents et Layout/SkeldVentPlan).
    /// </summary>
    [ModdedToggleOption(TextKeys.SkeldBetterVents)]
    public bool BetterVents { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;
}
