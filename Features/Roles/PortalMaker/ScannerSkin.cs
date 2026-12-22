using System;
using System.Collections.Generic;
using HarmonyLib;
using ProjetMogus.Ui;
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
        var made = GameSpriteCopy.Make(
            source,
            point =>
            {
                var (r, g, b) = PortalRules.ToViolet(point.r, point.g, point.b, lastGreenHue);
                return new Color32(r, g, b, point.a);
            },
            "Violet", out changed, out var packed);
        if (packed)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Portails : image « {source.name} » rangée serrée ou tournée dans sa planche ; elle reste verte.");
        }

        if (made == null) return null;

        if (changed == 0)
        {
            var size = made.rect.size;
            ProjetMogusPlugin.Logger.LogInfo($"Portails : image « {source.name} » relue ({size.x:0} x {size.y:0}) : aucun point vert dedans, elle garde ses couleurs.");
        }

        return made;
    }
}
