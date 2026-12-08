using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Engineer;

/// <summary>
/// Réglages de l'Ingénieur, avec les valeurs de Better Other Roles : une réparation par partie
/// (jusqu'à trois), évents surlignés pour les imposteurs quand il est dans un évent.
/// </summary>
public class EngineerOptions : AbstractOptionGroup<ModEngineerRole>
{
    public override string GroupName => TextKeys.RoleEngineer;

    [ModdedNumberOption(TextKeys.EngineerFixes, 1, 3, 1)]
    public float Fixes { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = 1;

    [ModdedToggleOption(TextKeys.EngineerVentsHighlighted)]
    public bool VentsHighlighted { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;
}
