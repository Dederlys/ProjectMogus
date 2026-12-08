using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Bait;

/// <summary>
/// Réglages de l'Appât. MiraAPI ne crée pas seul le nombre et la chance d'un modificateur :
/// ils sont ici, avec les réglages de Better Other Roles (délai du signalement entre 0 et 10 s,
/// 0 par défaut ; éclair pour le tueur, actif par défaut).
/// </summary>
/// <remarks>
/// Chance à 0 par défaut, comme les rôles : l'Appât n'apparaît que si l'hôte le règle. Le
/// nombre monte jusqu'à 15 : avec 100 % de chance, tous les joueurs sont Appât, ce qui permet
/// de l'essayer seul avec des joueurs de test.
/// </remarks>
public class BaitOptions : AbstractOptionGroup<BaitModifier>
{
    public override string GroupName => TextKeys.ModifierBait;

    [ModdedNumberOption(TextKeys.BaitAmount, 0, 15, 1)]
    public float Amount { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedNumberOption(TextKeys.BaitChance, 0, 100, 10, MiraNumberSuffixes.Percent)]
    public float Chance { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedNumberOption(TextKeys.BaitDelayMin, 0, 10, 1, MiraNumberSuffixes.Seconds)]
    public float DelayMin { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedNumberOption(TextKeys.BaitDelayMax, 0, 10, 1, MiraNumberSuffixes.Seconds)]
    public float DelayMax { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 0;

    [ModdedToggleOption(TextKeys.BaitWarnKiller)]
    public bool WarnKiller { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
