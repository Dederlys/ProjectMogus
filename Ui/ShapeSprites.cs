using System;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Petites formes dessinées par le code (pas d'image à embarquer) : une pastille ronde
/// avec contour, étirable en longueur sans déformer ses bouts arrondis.
/// </summary>
public static class ShapeSprites
{
    /// <summary>
    /// Crée une pastille de <paramref name="diameter"/> pixels. Ses bords gauche et droit sont
    /// déclarés fixes : avec un SpriteRenderer en mode « Sliced », seule la partie centrale s'étire.
    /// </summary>
    /// <param name="worldHeight">Hauteur voulue à l'écran, en unités du jeu.</param>
    public static Sprite CreatePill(int diameter, float worldHeight, Color fill, Color outline, float outlinePixels)
    {
        var radius = diameter / 2f;
        // Deux colonnes centrales en plus du disque : c'est elles qui s'étirent.
        var width = diameter + 2;
        var texture = new Texture2D(width, diameter, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        for (var y = 0; y < diameter; y++)
        {
            for (var x = 0; x < width; x++)
            {
                // Distance du centre du pixel à l'axe de la pastille (segment horizontal).
                var px = x + 0.5f;
                var py = y + 0.5f;
                var nearestX = Mathf.Clamp(px, radius, width - radius);
                var distance = MathF.Sqrt((px - nearestX) * (px - nearestX) + (py - radius) * (py - radius));

                // Bords lissés sur un pixel.
                var inside = Mathf.Clamp01(radius - distance + 0.5f);
                var core = Mathf.Clamp01(radius - outlinePixels - distance + 0.5f);
                var color = Color.Lerp(outline, fill, core);
                color.a *= inside;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply(false, true);

        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, diameter),
            new Vector2(0.5f, 0.5f),
            diameter / worldHeight,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, 0f, radius, 0f));
        // Sans cela, le jeu décharge l'image au changement de scène.
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    /// <summary>
    /// Crée un symbole d'évent : un rectangle aux coins arrondis de la couleur donnée, avec un
    /// contour sombre et des lamelles horizontales, comme la grille d'un évent vue de dessus.
    /// </summary>
    /// <param name="worldHeight">Hauteur voulue à l'écran, en unités du jeu.</param>
    public static Sprite CreateVent(int width, int height, float worldHeight, Color fill)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var outline = Shade(fill, 0.25f);
        var slat = Shade(fill, 0.62f);
        var corner = height * 0.26f;
        var outlinePixels = height * 0.11f;
        // Les lamelles restent à l'écart du contour.
        var slatMargin = outlinePixels + height * 0.10f;
        const int slatCount = 4;
        var slatSpacing = (height - 2f * slatMargin) / slatCount;
        var slatHalfThickness = slatSpacing * 0.22f;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                // Distance signée au bord du rectangle arrondi : négative à l'intérieur.
                var qx = MathF.Abs(x + 0.5f - width / 2f) - (width / 2f - corner);
                var qy = MathF.Abs(y + 0.5f - height / 2f) - (height / 2f - corner);
                var outside = MathF.Sqrt(MathF.Max(qx, 0f) * MathF.Max(qx, 0f) + MathF.Max(qy, 0f) * MathF.Max(qy, 0f));
                var distance = outside + MathF.Min(MathF.Max(qx, qy), 0f) - corner;

                // Bords lissés sur un pixel.
                var inside = Mathf.Clamp01(0.5f - distance);
                var core = Mathf.Clamp01(-distance - outlinePixels + 0.5f);
                var slatArea = Mathf.Clamp01(-distance - slatMargin + 0.5f);

                // Écart à la lamelle la plus proche (leurs axes sont au milieu de chaque bande).
                var band = (y + 0.5f - slatMargin) / slatSpacing;
                var toAxis = MathF.Abs(band - MathF.Floor(band) - 0.5f) * slatSpacing;
                var onSlat = Mathf.Clamp01(slatHalfThickness - toAxis + 0.5f) * slatArea;

                var color = Color.Lerp(outline, Color.Lerp(fill, slat, onSlat), core);
                color.a = inside;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply(false, true);

        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            height / worldHeight,
            0,
            SpriteMeshType.FullRect);
        // Sans cela, le jeu décharge l'image au changement de scène.
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    /// <summary>Même couleur, plus sombre (0 = noir, 1 = inchangée).</summary>
    private static Color Shade(Color color, float factor) =>
        new(color.r * factor, color.g * factor, color.b * factor, 1f);
}
