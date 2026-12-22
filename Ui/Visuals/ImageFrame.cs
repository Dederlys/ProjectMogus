using System;

namespace ProjetMogus.Ui;

/// <summary>
/// Une image telle qu'elle est dans son fichier : son cadre, et la boîte de ce qui y est
/// réellement dessiné. Toutes les mesures sont en points du fichier.
/// </summary>
/// <param name="Width">Largeur du fichier.</param>
/// <param name="Height">Hauteur du fichier.</param>
/// <param name="DrawnWidth">Largeur de la boîte du dessin (points assez opaques).</param>
/// <param name="DrawnHeight">Hauteur de la boîte du dessin.</param>
/// <param name="DrawnOffsetX">Écart du centre du dessin au centre du fichier, vers la droite.</param>
/// <param name="DrawnOffsetY">Écart du centre du dessin au centre du fichier, vers le haut.</param>
public readonly record struct ImageFrame(
    int Width, int Height, int DrawnWidth, int DrawnHeight, float DrawnOffsetX, float DrawnOffsetY);

/// <summary>
/// Où poser une image dans une toile, et à quelle densité l'afficher, pour qu'elle tienne à
/// l'écran la place d'une image de référence.
/// </summary>
/// <param name="PixelsPerUnit">Points par unité du jeu de l'image affichée.</param>
/// <param name="CanvasWidth">Largeur de la toile, en points de l'image affichée.</param>
/// <param name="CanvasHeight">Hauteur de la toile.</param>
/// <param name="DrawnX">Colonne de la toile où commence le dessin (depuis la gauche).</param>
/// <param name="DrawnY">Ligne de la toile où commence le dessin (depuis le bas).</param>
public readonly record struct ImageFit(float PixelsPerUnit, int CanvasWidth, int CanvasHeight, int DrawnX, int DrawnY);

/// <summary>
/// Règle de taille des images de la version artistes. Leurs fichiers n'ont ni la taille ni les
/// marges des images d'origine (256 x 256 au lieu de 112 x 112, de 48 x 36 pour le sang…), et
/// personne ne les retouche : c'est l'affichage qui compense.
/// </summary>
/// <remarks>
/// Le dessin (sans ses marges) prend à l'écran la taille du dessin d'origine : son plus grand
/// côté est le même. Il est posé dans une toile vide qui a la taille du cadre d'origine, son
/// centre décalé comme l'était celui du dessin d'origine. Le code qui lit la taille d'une image
/// (<c>sprite.bounds</c>) trouve ainsi la même valeur dans les deux versions, et ce qui tourne ou
/// se place autour du centre de l'image tourne et se place au même endroit.
/// </remarks>
public static class ImageFitRules
{
    /// <summary>
    /// Opacité (sur 255) au-dessus de laquelle un point fait partie du dessin : le halo presque
    /// invisible autour d'un dessin lissé n'en fait pas partie.
    /// </summary>
    public const byte DrawnAlpha = 16;

    /// <summary>
    /// Place d'un dessin de <paramref name="drawnWidth"/> x <paramref name="drawnHeight"/> points
    /// pour qu'il tienne à l'écran la place du dessin de <paramref name="reference"/>, affichée à
    /// <paramref name="referencePixelsPerUnit"/> points par unité.
    /// </summary>
    /// <remarks>
    /// Un dessin plus large ou plus haut que le cadre d'origine n'est jamais coupé : la toile
    /// s'agrandit dans ce sens, et le dessin y est centré. Un dessin que son décalage ferait
    /// sortir du cadre est ramené au bord.
    /// </remarks>
    public static ImageFit Fit(int drawnWidth, int drawnHeight, ImageFrame reference, float referencePixelsPerUnit)
    {
        if (drawnWidth <= 0 || drawnHeight <= 0) throw new ArgumentException("Dessin vide.");

        var referenceSide = Math.Max(reference.DrawnWidth, reference.DrawnHeight);
        if (referenceSide <= 0 || referencePixelsPerUnit <= 0f) throw new ArgumentException("Image de référence vide.");

        // Points de cette image pour un point de l'image de référence.
        var ratio = Math.Max(drawnWidth, drawnHeight) / (float)referenceSide;
        var (canvasWidth, drawnX) = Along(drawnWidth, reference.Width * ratio, reference.DrawnOffsetX * ratio);
        var (canvasHeight, drawnY) = Along(drawnHeight, reference.Height * ratio, reference.DrawnOffsetY * ratio);
        return new ImageFit(referencePixelsPerUnit * ratio, canvasWidth, canvasHeight, drawnX, drawnY);
    }

    // Sur un axe : taille de la toile et début du dessin, pour un cadre et un décalage du centre donnés.
    private static (int Canvas, int Start) Along(int drawn, float frame, float offset)
    {
        var canvas = Math.Max(1, (int)MathF.Round(frame));
        if (drawn >= canvas) return (drawn, 0);

        var start = (int)MathF.Round(((canvas - drawn) / 2f) + offset);
        return (canvas, Math.Clamp(start, 0, canvas - drawn));
    }
}
