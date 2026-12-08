using System.Runtime.CompilerServices;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using ProjetMogus.Localization;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Ce que la carte du jeu (touche Carte) affiche en plus. Vaut pour toutes les cartes.
/// Les titres sont des clés de traduction (voir Localization/TextKeys.cs).
/// </summary>
public class MapDisplayOptions : AbstractOptionGroup
{
    public override string GroupName => TextKeys.MapDisplay;
    public override uint GroupPriority => 2;

    /// <summary>Évents dessinés sur la carte, une couleur par réseau (voir Layout/VentMapMarkers).</summary>
    [ModdedEnumOption<VentMapVisibility>(
        TextKeys.MapDisplayVents,
        new[] { TextKeys.MapDisplayVentsHidden, TextKeys.MapDisplayVentsImpostors, TextKeys.MapDisplayVentsEveryone })]
    public VentMapVisibility VentsOnMap { [MethodImpl(MethodImplOptions.NoInlining)] get; set; } = VentMapVisibility.Hidden;
}

/// <summary>Qui voit les évents sur la carte du jeu.</summary>
public enum VentMapVisibility
{
    Hidden = 0,
    Impostors = 1,
    Everyone = 2,
}
