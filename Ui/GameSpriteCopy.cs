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

    /// <summary>
    /// Découpe cette image du jeu en plusieurs copies de même taille et de même point d'attache :
    /// chaque point visible va dans une seule copie, à sa couleur d'origine, et reste transparent
    /// dans les autres. Superposées, les copies redonnent l'image ; chacune peut alors recevoir
    /// sa propre teinte. Nul si l'image ne peut pas être relue.
    /// </summary>
    /// <param name="parts">Nombre de copies.</param>
    /// <param name="partsOf">Copie de chaque point, rangés ligne par ligne (ligne 0 en bas), d'après la largeur, la hauteur et les points dessinés (non transparents) de l'image.</param>
    /// <param name="counts">Nombre de points visibles de chaque copie.</param>
    /// <param name="packed">Vrai si l'image n'a pas été copiée parce qu'elle est rangée serrée ou tournée dans une planche.</param>
    public static Sprite[]? Split(
        Sprite source, int parts, Func<int, int, bool[], int[]> partsOf, string nameSuffix, out int[] counts, out bool packed)
    {
        counts = new int[Math.Max(parts, 0)];
        packed = false;
        var texture = source.texture;
        if (texture == null || parts <= 0) return null;

        if (source.packed && (source.packingMode == SpritePackingMode.Tight || source.packingRotation != SpritePackingRotation.None))
        {
            packed = true;
            return null;
        }

        var zone = source.textureRect;
        var width = Mathf.RoundToInt(zone.width);
        var height = Mathf.RoundToInt(zone.height);
        if (width <= 0 || height <= 0) return null;

        var surface = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Texture2D read;
        try
        {
            Graphics.Blit(texture, surface);
            RenderTexture.active = surface;
            read = new Texture2D(width, height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(zone.x, zone.y, width, height), 0, 0);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(surface);
        }

        Color32[] points = read.GetPixels32();
        UnityEngine.Object.Destroy(read);

        var made = new Color32[parts][];
        for (var part = 0; part < parts; part++) made[part] = new Color32[points.Length];

        var drawn = new bool[points.Length];
        for (var index = 0; index < points.Length; index++) drawn[index] = points[index].a != 0;

        var chosen = partsOf(width, height, drawn);
        if (chosen == null || chosen.Length != points.Length) return null;

        for (var index = 0; index < points.Length; index++)
        {
            var point = points[index];
            if (point.a == 0) continue;

            var part = chosen[index];
            if (part < 0 || part >= parts) continue;

            made[part][index] = point;
            counts[part]++;
        }

        var offset = source.textureRectOffset;
        var pivot = new Vector2((source.pivot.x - offset.x) / width, (source.pivot.y - offset.y) / height);
        var sprites = new Sprite[parts];
        for (var part = 0; part < parts; part++)
        {
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
            copy.SetPixels32(made[part]);
            copy.Apply(false, true);
            copy.filterMode = texture.filterMode;
            copy.wrapMode = TextureWrapMode.Clamp;
            copy.hideFlags = HideFlags.HideAndDontSave;

            sprites[part] = Sprite.Create(copy, new Rect(0f, 0f, width, height), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprites[part].name = source.name + nameSuffix + (part + 1);
            sprites[part].hideFlags = HideFlags.HideAndDontSave;
        }

        return sprites;
    }
}
