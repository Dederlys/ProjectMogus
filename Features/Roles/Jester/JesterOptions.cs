using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Roles.Jester;

/// <summary>
/// Réglages du Bouffon, affichés par MiraAPI avec le rôle. Mêmes réglages et mêmes valeurs par
/// défaut que dans Better Other Roles.
/// </summary>
public class JesterOptions : AbstractOptionGroup<JesterRole>
{
    public override string GroupName => TextKeys.RoleJester;

    [ModdedToggleOption(TextKeys.JesterCanCallMeeting)]
    public bool CanCallMeeting { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = true;

    [ModdedToggleOption(TextKeys.JesterImpostorVision)]
    public bool ImpostorVision { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;
}
