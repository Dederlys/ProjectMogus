using System.Collections;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Modèle de la carte Polus, chargé à la demande pour lui emprunter des objets absents des
/// autres cartes (console de signes vitaux, socle du scanner pour les portails). Voir <see cref="ShipPrefabLoader"/>.
/// </summary>
internal static class PolusAssets
{
    private static readonly ShipPrefabLoader Loader = new(MapNames.Polus, "Polus");

    /// <summary>Le modèle de Polus, ou null tant qu'il n'est pas chargé.</summary>
    public static GameObject? Prefab => Loader.Prefab;

    /// <summary>Charge le modèle de Polus s'il ne l'est pas déjà. À lancer comme coroutine.</summary>
    public static IEnumerator CoLoad() => Loader.CoLoad();

    /// <summary>Rend le modèle au jeu ; hors partie seulement, une carte peut s'en servir.</summary>
    public static void Release() => Loader.Release();
}
