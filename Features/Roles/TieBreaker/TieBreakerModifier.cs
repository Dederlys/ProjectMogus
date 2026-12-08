using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Modifiers.Types;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.TieBreaker;

/// <summary>
/// Départage : modificateur, donné en plus du rôle. Quand un vote finit sur une égalité en
/// tête, le vote de ce joueur l'emporte (voir <see cref="TieBreakerRule"/>, appliquée avec le
/// vote double du Maire dans MayorVoteEvents). Un seul par partie ; personne ne sait qui l'a, pas
/// même lui, sauf en partie de test (voir <see cref="ModifierVisibility"/>).
/// </summary>
public class TieBreakerModifier : GameModifier
{
    public override string ModifierNameLocale => TextKeys.ModifierTieBreaker;
    public override string ModifierMedDescriptionLocale => TextKeys.ModifierTieBreakerMed;
    public override string ModifierWikiDescriptionLocale => TextKeys.ModifierTieBreakerWiki;

    public override string GetDescription() => Texts.Get(TextKeys.ModifierTieBreakerMed);

    public override bool HideOnUi => ModifierVisibility.IsHidden(this);

    public override int GetAssignmentChance() => (int)OptionGroupSingleton<TieBreakerOptions>.Instance.Chance;

    public override int GetAmountPerGame() => (int)OptionGroupSingleton<TieBreakerOptions>.Instance.Amount;

    public override bool IsModifierValidOn(RoleBehaviour role) => OneModifier.Allows(role);
}

/// <summary>Réglages du Départage : sa chance d'apparaître (0 par défaut, comme les rôles), et 0 ou 1 par partie.</summary>
public class TieBreakerOptions : AbstractOptionGroup<TieBreakerModifier>
{
    public override string GroupName => TextKeys.ModifierTieBreaker;

    [ModdedNumberOption(TextKeys.TieBreakerChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float Chance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedNumberOption(TextKeys.TieBreakerAmount, 0, 1, 1)]
    public float Amount { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;
}
