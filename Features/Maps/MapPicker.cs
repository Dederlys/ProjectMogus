using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Tirage pondéré d'une carte. Sans dépendance au jeu, pour pouvoir être testé seul
/// (voir tests/ProjetMogus.Tests).
/// </summary>
public static class MapPicker
{
    /// <summary>
    /// Cartes qui peuvent sortir : celles dont les chances sont positives, moins la carte
    /// précédente si l'anti-répétition est active et qu'il reste une autre carte possible.
    /// </summary>
    /// <param name="excludedMapId">La carte précédente si elle a été écartée, sinon null.</param>
    public static List<(int MapId, float Weight)> GetCandidates(
        IReadOnlyList<(int MapId, float Weight)> weights,
        int? lastMapId,
        bool avoidRepeat,
        out int? excludedMapId)
    {
        excludedMapId = null;

        var candidates = new List<(int MapId, float Weight)>();
        foreach (var entry in weights)
        {
            if (entry.Weight > 0f) candidates.Add(entry);
        }

        // On n'écarte la carte précédente que s'il reste une autre carte possible.
        if (avoidRepeat && lastMapId.HasValue && candidates.Count > 1)
        {
            var last = lastMapId.Value;
            if (candidates.RemoveAll(entry => entry.MapId == last) > 0) excludedMapId = last;
        }

        return candidates;
    }

    /// <summary>
    /// Tire une carte parmi les candidates, selon leurs poids relatifs (ils n'ont pas besoin
    /// de totaliser 100).
    /// </summary>
    /// <returns>L'identifiant de la carte tirée, ou null s'il n'y a aucune candidate.</returns>
    public static int? PickAmong(IReadOnlyList<(int MapId, float Weight)> candidates, Random random)
    {
        if (candidates.Count == 0) return null;

        var total = 0f;
        foreach (var entry in candidates) total += entry.Weight;

        var roll = random.NextDouble() * total;
        foreach (var entry in candidates)
        {
            roll -= entry.Weight;
            if (roll < 0) return entry.MapId;
        }

        // Arrondi flottant : on retombe sur la dernière carte possible.
        return candidates[^1].MapId;
    }

    /// <summary>Tire une carte : <see cref="GetCandidates"/> puis <see cref="PickAmong"/>.</summary>
    /// <returns>L'identifiant de la carte tirée, ou null si aucune carte n'a de poids positif.</returns>
    public static int? Pick(
        IReadOnlyList<(int MapId, float Weight)> weights,
        int? lastMapId,
        bool avoidRepeat,
        Random random)
    {
        return PickAmong(GetCandidates(weights, lastMapId, avoidRepeat, out _), random);
    }
}
