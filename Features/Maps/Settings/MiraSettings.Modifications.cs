using System.Runtime.CompilerServices;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Maps.Settings;

/// <summary>
/// Modifications de MIRA HQ elle-même. Écrit à la main et propre à cette carte :
/// outils/generer-cartes.ps1 ne régénère que MiraSettings.cs ; les options s'ajoutent au même
/// groupe de réglages.
/// </summary>
public sealed partial class MiraSettings
{
    /// <summary>
    /// La table d'administration montre un groupe de joueurs par aile au lieu d'un compteur par
    /// salle, sur la carte recolorée par aile (voir Layout/MiraAdminView). Cochée par défaut :
    /// décision de l'utilisateur du 23 décembre 2026.
    /// </summary>
    [ModdedToggleOption(TextKeys.MiraAdminByWings)]
    public bool AdminByWings { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
