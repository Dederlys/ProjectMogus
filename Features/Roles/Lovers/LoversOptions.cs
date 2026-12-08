using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Réglages des Amoureux, avec les bornes et valeurs par défaut de Better Other Roles : pas
/// de couple par défaut (chance à 0), jamais d'imposteur dans le couple, pas de mort liée.
/// Le couple n'est pas un modificateur de MiraAPI (il faut lier deux joueurs précis) : ses
/// réglages sont un groupe à part, rangé avec les modificateurs (<see cref="ModifierMenu.ModifierTab"/>),
/// et c'est l'hôte qui le tire (<see cref="LoversState"/>).
/// </summary>
public class LoversOptions : AbstractOptionGroup
{
    public override string GroupName => TextKeys.Lovers;
    public override MenuCategory ParentMenu => MenuCategory.Modifiers;

    [ModdedNumberOption(TextKeys.LoversChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float Chance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    /// <summary>Nombre de couples, 0 ou 1 : les amoureux vont par deux (demande de l'utilisateur, 8 décembre 2026).</summary>
    [ModdedNumberOption(TextKeys.LoversAmount, 0, 1, 1)]
    public float Amount { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedNumberOption(TextKeys.LoversImpostorChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float ImpostorChance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedToggleOption(TextKeys.LoversBothDie)]
    public bool BothDie { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    /// <summary>Discussion du couple pendant les manches (voir <see cref="LoversChat"/>).</summary>
    [ModdedToggleOption(TextKeys.LoversChat)]
    public bool Chat { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
