using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Modifiers.Types;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Chameleon;

/// <summary>
/// Caméléon : modificateur, donné en plus du rôle, à n'importe quel joueur (imposteur et neutre
/// compris). Immobile, il devient peu à peu transparent pour les autres ; dès qu'il bouge, il
/// redevient visible. Voir <see cref="ChameleonState"/> et <see cref="ChameleonRules"/>.
/// </summary>
public class ChameleonModifier : GameModifier
{
    public override string ModifierNameLocale => TextKeys.ModifierChameleon;
    public override string ModifierMedDescriptionLocale => TextKeys.ModifierChameleonMed;
    public override string ModifierWikiDescriptionLocale => TextKeys.ModifierChameleonWiki;

    public override string GetDescription() => Texts.Get(TextKeys.ModifierChameleonMed);

    public override bool HideOnUi => ModifierVisibility.IsHidden(this);

    public override int GetAssignmentChance() => (int)OptionGroupSingleton<ChameleonOptions>.Instance.Chance;

    public override int GetAmountPerGame() => (int)OptionGroupSingleton<ChameleonOptions>.Instance.Amount;

    public override bool IsModifierValidOn(RoleBehaviour role) => OneModifier.Allows(role);
}

/// <summary>
/// Réglages du Caméléon, avec les bornes et valeurs par défaut de Better Other Roles : 3 s
/// d'attente, 1 s de fondu, invisible à la fin (0 %). Nombre 0 permis, comme les autres modificateurs.
/// </summary>
public class ChameleonOptions : AbstractOptionGroup<ChameleonModifier>
{
    public override string GroupName => TextKeys.ModifierChameleon;

    [ModdedNumberOption(TextKeys.ChameleonChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float Chance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedNumberOption(TextKeys.ChameleonAmount, 0, 15, 1)]
    public float Amount { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedNumberOption(TextKeys.ChameleonHoldTime, 1, 10, 0.5f, MiraNumberSuffixes.Seconds)]
    public float HoldTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 3;

    [ModdedNumberOption(TextKeys.ChameleonFadeTime, 0.25f, 10, 0.25f, MiraNumberSuffixes.Seconds)]
    public float FadeTime { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedNumberOption(TextKeys.ChameleonMinVisibility, 0, 50, 10, MiraNumberSuffixes.Percent)]
    public float MinVisibility { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;
}
