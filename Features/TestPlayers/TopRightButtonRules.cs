using System;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Taille et rang des boutons de développement ajoutés à la rangée du haut à droite (paramètres,
/// carte, guide). Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class TopRightButtonRules
{
    /// <summary>Largeur minimale d'un bouton, en part de la case : en dessous, difficile à toucher sur Android.</summary>
    public const float MinCellShare = 0.65f;

    /// <summary>Largeur maximale d'un bouton, en part de la case : au-delà, il mord sur son voisin.</summary>
    public const float MaxCellShare = 0.95f;

    /// <summary>
    /// Échelle à donner au bouton pour qu'il ait la largeur du bouton de la carte, bornée par la
    /// case. Largeur de la carte inconnue (zéro) : la largeur maximale permise.
    /// </summary>
    /// <param name="mapWidth">Largeur affichée du bouton de la carte.</param>
    /// <param name="iconWidth">Largeur de l'icône du bouton à l'échelle 1.</param>
    /// <param name="cellWidth">Largeur d'une case de la rangée.</param>
    /// <returns>L'échelle, ou 0 si elle ne peut pas être calculée.</returns>
    public static float Scale(float mapWidth, float iconWidth, float cellWidth)
    {
        if (!(iconWidth > 0f) || !(cellWidth > 0f)) return 0f;

        var largest = cellWidth * MaxCellShare;
        var width = mapWidth > 0f ? Math.Clamp(mapWidth, cellWidth * MinCellShare, largest) : largest;
        return width / iconWidth;
    }

    /// <summary>
    /// Vrai si le bouton doit (re)passer au bout de la rangée : il n'y est pas encore, ou MiraAPI
    /// vient de remettre son bouton de guide après lui.
    /// </summary>
    /// <param name="guideIndex">Rang du bouton de guide, ou -1 s'il n'est pas dans cette rangée.</param>
    public static bool MustMove(bool inRow, int index, int guideIndex) => !inRow || index < guideIndex;
}
