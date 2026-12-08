using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Medic;

/// <summary>
/// Réglages du Médecin, d'après Better Other Roles : actif dès le clic, tentatives de meurtre
/// signalées à personne. Écarts demandés par l'utilisateur le 7 décembre 2026 : bouclier vu du
/// protégé et du Médecin seulement (de tous dans le mod d'origine), après un délai pour le
/// protégé, et perdu à la mort du Médecin. Le délai et la perte sont des réglages à nous.
/// </summary>
public class MedicOptions : AbstractOptionGroup<MedicRole>
{
    public override string GroupName => TextKeys.RoleMedic;

    [ModdedEnumOption<ShieldVisibility>(
        TextKeys.MedicShowShield,
        new[] { TextKeys.MedicShowShieldEveryone, TextKeys.MedicShowShieldBoth, TextKeys.MedicShowShieldMedic })]
    public ShieldVisibility ShowShield { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = ShieldVisibility.ShieldedAndMedic;

    [ModdedEnumOption<ShieldActivation>(
        TextKeys.MedicActivation,
        new[] { TextKeys.MedicActivationInstantly, TextKeys.MedicActivationVisibleLater, TextKeys.MedicActivationLater })]
    public ShieldActivation Activation { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = ShieldActivation.Instantly;

    /// <summary>Temps avant que le contour se voie, sauf pour le Médecin et les fantômes : sinon le protégé devine qui l'a posé.</summary>
    [ModdedNumberOption(TextKeys.MedicDisplayDelay, 0, 60, 5, MiraNumberSuffixes.Seconds)]
    public float DisplayDelay { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 15f;

    [ModdedToggleOption(TextKeys.MedicSeesAttempt)]
    public bool MedicSeesAttempt { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.MedicShieldedSeesAttempt)]
    public bool ShieldedSeesAttempt { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.MedicShieldLostOnDeath)]
    public bool ShieldLostOnDeath { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
