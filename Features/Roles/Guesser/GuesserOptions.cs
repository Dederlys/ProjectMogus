using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Réglages du Devin maléfique, avec les bornes et valeurs par défaut de Better Other Roles :
/// 2 tirs par partie, un seul par réunion, bouclier du Médecin ignoré. Le Devin gentil partage
/// ces réglages, sauf le nombre de tirs, qui a le sien (<see cref="NiceGuesserOptions"/>).
/// </summary>
public class GuesserOptions : AbstractOptionGroup<EvilGuesserRole>
{
    public override string GroupName => TextKeys.RoleEvilGuesser;

    // 0 s'affiche « ∞ » : devinettes sans limite (ajout du 13 décembre 2026 ; Better Other Roles va de 1 à 15).
    [ModdedNumberOption(TextKeys.GuesserShots, 0, 15, 1, MiraAPI.Utilities.MiraNumberSuffixes.None, zeroInfinity: true)]
    public float Shots { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedToggleOption(TextKeys.GuesserMultipleShots)]
    public bool MultipleShots { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.GuesserIgnoreShield)]
    public bool IgnoreShield { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    // Réglage du mod (Better Other Roles n'en a pas : son Devin maléfique vise tout le monde).
    // Coché par défaut pour faire comme lui ; décoché, il épargne ses coéquipiers imposteurs.
    [ModdedToggleOption(TextKeys.GuesserCanGuessImpostors)]
    public bool CanGuessImpostors { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
