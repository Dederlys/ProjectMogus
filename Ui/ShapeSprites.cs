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
}
