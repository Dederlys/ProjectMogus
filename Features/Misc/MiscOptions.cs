using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Règles diverses qui ne dépendent ni d'une carte ni des tâches.
/// Les titres sont des clés de traduction (voir Localization/TextKeys.cs).
/// </summary>
public class MiscOptions : AbstractOptionGroup
{
    public override string GroupName => TextKeys.Misc;
    public override uint GroupPriority => 3;

    /// <summary>
    /// Le familier d'un joueur mort n'est plus affiché chez les joueurs vivants ; les fantômes
    /// continuent de le voir (voir DeadPetPatches).
    /// </summary>
    [ModdedToggleOption(TextKeys.MiscHideDeadPets)]
    public bool HideDeadPets { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = false;
}
