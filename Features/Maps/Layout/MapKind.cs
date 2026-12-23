namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Reconnaît la carte en cours. Ne pas se fier à <c>ShipStatus.Type</c> pour The Skeld : le jeu
/// donne aussi le type « Ship » à The Airship (vu dans le journal du 3 décembre : les
/// modifications de The Skeld s'appliquaient sur The Airship).
/// </summary>
internal static class MapKind
{
    /// <summary>Vrai sur The Skeld et sa variante inversée, faux sur toutes les autres cartes.</summary>
    public static bool IsSkeld(ShipStatus? ship) => ship != null && ship.TryCast<SkeldShipStatus>() != null;

    /// <summary>Vrai sur MIRA HQ seulement.</summary>
    public static bool IsMira(ShipStatus? ship) => ship != null && ship.TryCast<MiraShipStatus>() != null;
}
