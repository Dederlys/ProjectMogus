using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.PortalMaker;

/// <summary>
/// Les anneaux de l'animation du scanner de l'infirmerie, le vert passé au violet, pendant
/// l'attente avant un passage (demande de l'utilisateur, 4 décembre 2026) : l'image du jeu est
/// relue en mémoire, point par point, et recolorée (<see cref="PortalRules.ToViolet"/>). Le socle
/// posé sur la carte est recoloré de la même façon, une fois pour toutes : voir <see cref="PortalPad"/>.
/// </summary>
[HarmonyPatch]
public static class ScannerSkin
{
    // Image du jeu (par son numéro d'objet) -> sa copie violette ; nul si la copie a échoué.
    private static readonly Dictionary<int, Sprite?> Violets = new();
    // Numéros des copies : une copie redemandée est rendue telle quelle.
    private static readonly HashSet<int> Made = new();

    // Nouvelle carte : les images de l'ancienne sont parties avec elle.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        foreach (var sprite in Violets.Values)
        {
            if (sprite == null) continue;

            var texture = sprite.texture;
            Object.Destroy(sprite);
            if (texture != null) Object.Destroy(texture);
        }

        Violets.Clear();
        Made.Clear();
    }

    /// <summary>
    /// La copie violette de cette image du jeu, faite une fois puis gardée ; nul si l'image ne
    /// peut pas être relue (elle reste alors verte).
    /// </summary>
    public static Sprite? Violet(Sprite? source)
    {
        if (source == null) return null;

        var id = source.GetInstanceID();
        if (Made.Contains(id)) return source;
        if (Violets.TryGetValue(id, out var known)) return known;

        Sprite? made = null;
        try
        {
            made = Recolor(source, PortalRules.LastGreenHue, out _);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Portails : image « {source.name} » non recolorée, elle reste verte : {exception.Message}");
        }

        Violets[id] = made;
        if (made != null) Made.Add(made.GetInstanceID());
        return made;
    }

    /// <summary>
    /// Copie recolorée d'une image du jeu, indépendante de l'original ; nul si elle ne peut pas être
    /// relue. À l'appelant de la garder ou de la détruire.
    /// </summary>
    /// <param name="changed">Nombre de points passés au violet.</param>
    internal static Sprite? Recolor(Sprite source, float lastGreenHue, out int changed)
    {
        changed = 0;
        var texture = source.texture;
        if (texture == null) return null;

        // Rangée serrée ou tournée dans une planche : sa zone n'est pas un simple rectangle.
        if (source.packed && (source.packingMode == SpritePackingMode.Tight || source.packingRotation != SpritePackingRotation.None))
        {
            ProjetMogusPlugin.Logger.LogWarning($"Portails : image « {source.name} » rangée serrée ou tournée dans sa planche ; elle reste verte.");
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

            var (r, g, b) = PortalRules.ToViolet(point.r, point.g, point.b, lastGreenHue);
            if (r == point.r && g == point.g && b == point.b) continue;

            points[index] = new Color32(r, g, b, point.a);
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
        var made = Sprite.Create(copy, new Rect(0f, 0f, width, height), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        made.name = source.name + "Violet";
        made.hideFlags = HideFlags.HideAndDontSave;

        if (changed == 0)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Portails : image « {source.name} » relue ({width} x {height}) : aucun point vert dedans, elle garde ses couleurs.");
        }

        return made;
    }
}
