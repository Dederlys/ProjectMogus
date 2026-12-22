using System;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Copie en mémoire d'une image du jeu, dont le mod peut changer les couleurs point par point.
/// Rien n'est écrit sur le disque et aucun fichier du jeu n'est distribué : la copie est faite
/// pendant le jeu, à partir de l'image que le joueur a déjà.
/// </summary>
public static class GameSpriteCopy
{
    /// <summary>
    /// Copie de cette image du jeu, indépendante de l'original ; nul si elle ne peut pas être
    /// relue. À l'appelant de la garder ou de la détruire.
    /// </summary>
    /// <param name="change">Nouvelle couleur d'un point qui n'est pas entièrement transparent.</param>
    /// <param name="nameSuffix">Ajouté au nom de l'image d'origine pour nommer la copie.</param>
    /// <param name="changed">Nombre de points dont la couleur a changé.</param>
    /// <param name="packed">Vrai si l'image n'a pas été copiée parce qu'elle est rangée serrée ou tournée dans une planche.</param>
    /// <param name="pixelsPerUnit">Points par unité de la copie ; ceux de l'original si rien n'est donné.</param>
    public static Sprite? Make(
        Sprite source, Func<Color32, Color32> change, string nameSuffix, out int changed, out bool packed, float? pixelsPerUnit = null)
    {
        changed = 0;
        packed = false;
        var texture = source.texture;
        if (texture == null) return null;

        // Rangée serrée ou tournée dans une planche : sa zone n'est pas un simple rectangle.
        if (source.packed && (source.packingMode == SpritePackingMode.Tight || source.packingRotation != SpritePackingRotation.None))
        {
            packed = true;
            return null;
        }

        var zone = source.textureRect;
        var width = Mathf.RoundToInt(zone.width);
        var height = Mathf.RoundToInt(zone.height);
        if (width <= 0 || height <= 0) return null;

        // Les images du jeu ne se lisent pas directement : on les recopie d'abord sur une surface de dessin.
        var surface = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Texture2D copy;
        try
        {
            Graphics.Blit(texture, surface);
            RenderTexture.active = surface;
            copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(zone.x, zone.y, width, height), 0, 0);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(surface);
        }

        var points = copy.GetPixels32();
        for (var index = 0; index < points.Length; index++)
        {
            var point = points[index];
            if (point.a == 0) continue;

            var made = change(point);
            if (made.r == point.r && made.g == point.g && made.b == point.b && made.a == point.a) continue;

            points[index] = made;
            changed++;
        }

        copy.SetPixels32(points);
        copy.Apply(false);
        copy.filterMode = texture.filterMode;
        copy.wrapMode = TextureWrapMode.Clamp;
        copy.hideFlags = HideFlags.HideAndDontSave;

        // Même point d'attache que l'image d'origine, ramené à la zone réellement dessinée.
        var offset = source.textureRectOffset;
        var pivot = new Vector2((source.pivot.x - offset.x) / width, (source.pivot.y - offset.y) / height);
        var sprite = Sprite.Create(
            copy, new Rect(0f, 0f, width, height), pivot, pixelsPerUnit ?? source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprite.name = source.name + nameSuffix;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
