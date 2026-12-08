using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Modifiers.Types;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Bloody;

/// <summary>
/// Sanglant : modificateur, donné en plus du rôle, à n'importe quel joueur (imposteur et neutre
/// compris). Quand il est tué par un autre joueur, son tueur laisse derrière lui des gouttes de
/// sang de sa couleur. Voir <see cref="BloodyState"/> et <see cref="BloodyRules"/>.
/// </summary>
public class BloodyModifier : GameModifier
{
    public override string ModifierNameLocale => TextKeys.ModifierBloody;
    public override string ModifierMedDescriptionLocale => TextKeys.ModifierBloodyMed;
    public override string ModifierWikiDescriptionLocale => TextKeys.ModifierBloodyWiki;

    public override string GetDescription() => Texts.Get(TextKeys.ModifierBloodyMed);

    public override bool HideOnUi => ModifierVisibility.IsHidden(this);

    public override int GetAssignmentChance() => (int)OptionGroupSingleton<BloodyOptions>.Instance.Chance;

    public override int GetAmountPerGame() => (int)OptionGroupSingleton<BloodyOptions>.Instance.Amount;

    public override bool IsModifierValidOn(RoleBehaviour role) => OneModifier.Allows(role);
}

/// <summary>Réglages du Sanglant, avec les bornes et valeurs par défaut de Better Other Roles (traînée de 10 s) ; nombre 0 permis, comme les autres modificateurs.</summary>
public class BloodyOptions : AbstractOptionGroup<BloodyModifier>
{
    public override string GroupName => TextKeys.ModifierBloody;

    [ModdedNumberOption(TextKeys.BloodyChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float Chance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedNumberOption(TextKeys.BloodyAmount, 0, 15, 1)]
    public float Amount { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedNumberOption(TextKeys.BloodyTrailDuration, 3, 60, 1, MiraNumberSuffixes.Seconds)]
    public float TrailDuration { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 10;
}
