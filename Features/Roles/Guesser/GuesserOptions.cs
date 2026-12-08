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

    [ModdedNumberOption(TextKeys.GuesserShots, 1, 15, 1)]
    public float Shots { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 2;

    [ModdedToggleOption(TextKeys.GuesserMultipleShots)]
    public bool MultipleShots { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;

    [ModdedToggleOption(TextKeys.GuesserIgnoreShield)]
    public bool IgnoreShield { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
