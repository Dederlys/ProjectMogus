using System.Collections;
using HarmonyLib;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Image de l'évent fermé de The Skeld, prise dans les fichiers du jeu : c'est le symbole des
/// évents sur la carte, quelle que soit la carte jouée (voir <see cref="VentMapMarkers"/>).
/// Sur The Skeld, elle est lue sur un évent de la carte quand celle-ci se met en place (tous
/// les évents sont alors fermés) ; sur les autres cartes, le modèle de The Skeld est chargé
/// pour la lui emprunter.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public static class SkeldVentSprite
{
    private static readonly ShipPrefabLoader Skeld = new(MapNames.Skeld, "The Skeld");

    private static Sprite? _sprite;

    /// <summary>L'image de l'évent fermé, ou null tant qu'elle n'est pas disponible.</summary>
    public static Sprite? Sprite => _sprite != null ? _sprite : null;

    public static void Postfix(ShipStatus __instance)
    {
        // Le jeu peut avoir déchargé l'image depuis la partie précédente : on la reprend à chaque carte.
        _sprite = null;

        if (MapKind.IsSkeld(__instance))
        {
            Take(__instance.gameObject, "la carte en cours");
            if (_sprite != null) return;
        }

        Coroutines.Start(CoBorrow());
    }

    private static IEnumerator CoBorrow()
    {
        yield return Skeld.CoLoad();

        var prefab = Skeld.Prefab;
        if (prefab == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Symbole d'évent : modèle de The Skeld indisponible, la carte gardera le symbole dessiné par le mod.");
            yield break;
        }

        Take(prefab, "le modèle de The Skeld");
    }

    private static void Take(GameObject root, string source)
    {
        var vent = root.GetComponentInChildren<Vent>(true);
        var renderer = vent == null ? null : vent.myRend != null ? vent.myRend : vent.GetComponent<SpriteRenderer>();
        var sprite = renderer == null ? null : renderer.sprite;
        if (sprite == null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Symbole d'évent : aucune image d'évent trouvée dans {source}.");
            return;
        }

        _sprite = sprite;
        var size = sprite.bounds.size;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Symbole d'évent : image « {sprite.name} » de l'évent « {vent!.name} », prise dans {source} " +
            $"(taille {size.x.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} x {size.y.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}).");
    }
}
