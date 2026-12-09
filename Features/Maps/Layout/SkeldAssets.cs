using System.Collections;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Modèle de la carte The Skeld, chargé à la demande pour lui emprunter ce qui manque aux autres
/// cartes (image de l'évent fermé, son de la carte refusée). Voir <see cref="ShipPrefabLoader"/>.
/// Il n'est jamais rendu au jeu : ce qu'on lui emprunte sert pendant toute la partie.
/// </summary>
internal static class SkeldAssets
{
    private static readonly ShipPrefabLoader Loader = new(MapNames.Skeld, "The Skeld");

    /// <summary>Le modèle de The Skeld, ou null tant qu'il n'est pas chargé.</summary>
    public static GameObject? Prefab => Loader.Prefab;

    /// <summary>Charge le modèle de The Skeld s'il ne l'est pas déjà. À lancer comme coroutine.</summary>
    public static IEnumerator CoLoad() => Loader.CoLoad();
}
