using System;
using System.Collections.Generic;
using ProjetMogus.Features.Maps;

namespace ProjetMogus.Tests;

/// <summary>Tirage au sort de la carte : poids, cartes à 0 et « jamais deux fois de suite ».</summary>
public static class MapPickerTests
{
    private const int Skeld = 0;
    private const int Mira = 1;
    private const int Polus = 2;
    private const int Airship = 4;
    private const int Fungle = 5;

    private const int Draws = 200_000;
    // Écart toléré sur une fréquence mesurée sur 200 000 tirages (bien au-delà du hasard).
    private const double Tolerance = 0.01;

    // Réglages utilisés en jeu le 3 décembre 2026 : Polus favorisée, Airship exclue.
    private static readonly (int MapId, float Weight)[] PolusFavoured =
    {
        (Skeld, 15), (Mira, 15), (Polus, 55), (Airship, 0), (Fungle, 15),
    };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Aucune carte possible : pas de tirage", NoCandidate));
        tests.Add(("Une seule carte possible : toujours elle, même si c'est la précédente", SingleCandidate));
        tests.Add(("Une carte à 0 % ne sort jamais", ZeroWeightNeverPicked));
        tests.Add(("Sans anti-répétition : les fréquences suivent les chances", FrequenciesFollowWeights));
        tests.Add(("Les chances n'ont pas besoin de totaliser 100", WeightsAreRelative));
        tests.Add(("Anti-répétition : jamais la carte précédente", NeverRepeats));
        tests.Add(("Anti-répétition : les autres cartes gardent leurs proportions", RepeatExclusionKeepsProportions));
        tests.Add(("Anti-répétition : fréquence réelle de la carte favorite sur une soirée", LongRunShareOfFavourite));
        tests.Add(("Anti-répétition avec deux cartes : alternance stricte", TwoMapsAlternate));
        tests.Add(("Anti-répétition désactivée : la carte précédente peut ressortir", RepeatAllowedWhenDisabled));
        tests.Add(("Carte précédente inconnue ou absente de la liste : tirage normal", UnknownPreviousMap));
        tests.Add(("Même graine, mêmes tirages", Deterministic));
        tests.Add(("Candidates : la carte précédente est écartée et signalée", CandidatesReportExclusion));
        tests.Add(("Candidates : seule la carte précédente est écartée, quelle qu'elle soit", OnlyPreviousMapIsExcluded));
    }

    private static void CandidatesReportExclusion()
    {
        var candidates = MapPicker.GetCandidates(PolusFavoured, Skeld, true, out var excluded);
        Check.Equal<int?>(Skeld, excluded, "carte écartée");
        Check.Equal(3, candidates.Count, "nombre de candidates");
        Check.True(candidates.Contains((Polus, 55f)), "Polus devrait rester candidate avec ses 55");

        // Anti-répétition désactivée : rien n'est écarté.
        candidates = MapPicker.GetCandidates(PolusFavoured, Skeld, false, out excluded);
        Check.Equal<int?>(null, excluded, "carte écartée sans anti-répétition");
        Check.Equal(4, candidates.Count, "nombre de candidates sans anti-répétition");

        // La précédente est la seule carte possible : on la garde.
        var single = new (int, float)[] { (Polus, 30) };
        candidates = MapPicker.GetCandidates(single, Polus, true, out excluded);
        Check.Equal<int?>(null, excluded, "carte écartée quand elle est seule");
        Check.Equal(1, candidates.Count, "nombre de candidates quand elle est seule");
    }

    private static void OnlyPreviousMapIsExcluded()
    {
        // Quelle que soit la carte précédente, toutes les autres cartes à chances positives
        // restent candidates avec leurs chances intactes (aucune carte « oubliée »).
        foreach (var previous in new[] { Skeld, Mira, Polus, Fungle })
        {
            var candidates = MapPicker.GetCandidates(PolusFavoured, previous, true, out var excluded);
            Check.Equal<int?>(previous, excluded, $"carte écartée après {previous}");
            foreach (var (mapId, weight) in PolusFavoured)
            {
                var expected = weight > 0f && mapId != previous;
                Check.Equal(expected, candidates.Contains((mapId, weight)), $"carte {mapId} candidate après {previous}");
            }
        }
    }

    private static void NoCandidate()
    {
        var weights = new (int, float)[] { (Skeld, 0), (Polus, 0) };
        Check.Equal<int?>(null, MapPicker.Pick(weights, null, true, new Random(1)), "tirage");
        Check.Equal<int?>(null, MapPicker.Pick(Array.Empty<(int, float)>(), Skeld, true, new Random(1)), "liste vide");
    }

    private static void SingleCandidate()
    {
        var weights = new (int, float)[] { (Skeld, 0), (Polus, 30), (Fungle, 0) };
        var random = new Random(2);
        for (var i = 0; i < 1000; i++)
        {
            Check.Equal<int?>(Polus, MapPicker.Pick(weights, Polus, true, random), "tirage");
        }
    }

    private static void ZeroWeightNeverPicked()
    {
        var counts = Count(PolusFavoured, lastMapId: null, avoidRepeat: false, seed: 3);
        Check.Equal(0, counts.GetValueOrDefault(Airship), "tirages de la carte à 0 %");
    }

    private static void FrequenciesFollowWeights()
    {
        var counts = Count(PolusFavoured, lastMapId: null, avoidRepeat: false, seed: 4);
        Check.Near(0.15, Share(counts, Skeld), Tolerance, "Skeld");
        Check.Near(0.15, Share(counts, Mira), Tolerance, "Mira");
        Check.Near(0.55, Share(counts, Polus), Tolerance, "Polus");
        Check.Near(0.15, Share(counts, Fungle), Tolerance, "Fungle");
    }

    private static void WeightsAreRelative()
    {
        // Total 40 : Polus pèse 30 sur 40, soit 75 %.
        var weights = new (int, float)[] { (Skeld, 10), (Polus, 30) };
        var counts = Count(weights, lastMapId: null, avoidRepeat: false, seed: 5);
        Check.Near(0.75, Share(counts, Polus), Tolerance, "Polus");
    }

    private static void NeverRepeats()
    {
        foreach (var previous in new[] { Skeld, Mira, Polus, Fungle })
        {
            var counts = Count(PolusFavoured, previous, avoidRepeat: true, seed: 6 + previous);
            Check.Equal(0, counts.GetValueOrDefault(previous), $"répétitions de la carte {previous}");
        }
    }

    private static void RepeatExclusionKeepsProportions()
    {
        // Après Skeld, il reste Mira 15, Polus 55, Fungle 15 : Polus sort 55 fois sur 85.
        var counts = Count(PolusFavoured, Skeld, avoidRepeat: true, seed: 7);
        Check.Near(55.0 / 85.0, Share(counts, Polus), Tolerance, "Polus après Skeld");
        Check.Near(15.0 / 85.0, Share(counts, Mira), Tolerance, "Mira après Skeld");

        // Après Polus, les trois autres se partagent le tirage à parts égales.
        counts = Count(PolusFavoured, Polus, avoidRepeat: true, seed: 8);
        Check.Near(1.0 / 3.0, Share(counts, Skeld), Tolerance, "Skeld après Polus");
        Check.Near(1.0 / 3.0, Share(counts, Fungle), Tolerance, "Fungle après Polus");
    }

    private static void LongRunShareOfFavourite()
    {
        // Parties enchaînées : chaque tirage écarte la carte de la partie précédente.
        // Polus ne peut pas sortir deux fois de suite ; après une autre carte elle sort 55 fois
        // sur 85. Sur la durée : p = (1 - p) x 55/85, soit p ≈ 39,3 % et non 55 %.
        var counts = Chain(PolusFavoured, avoidRepeat: true, seed: 9, out var repeats);
        Check.Equal(0, repeats, "répétitions");
        Check.Near(55.0 / 140.0, Share(counts, Polus), Tolerance, "part réelle de Polus");
        Check.Equal(0, counts.GetValueOrDefault(Airship), "tirages de la carte à 0 %");
    }

    private static void TwoMapsAlternate()
    {
        // Avec seulement deux cartes possibles, l'anti-répétition impose l'alternance :
        // les chances (ici 85 / 15) n'ont alors plus aucun effet.
        var weights = new (int, float)[] { (Skeld, 15), (Polus, 85) };
        var counts = Chain(weights, avoidRepeat: true, seed: 10, out var repeats);
        Check.Equal(0, repeats, "répétitions");
        Check.Near(0.5, Share(counts, Polus), 0.001, "part de Polus");
    }

    private static void RepeatAllowedWhenDisabled()
    {
        var counts = Chain(PolusFavoured, avoidRepeat: false, seed: 11, out var repeats);
        Check.True(repeats > 0, "aucune répétition alors que l'anti-répétition est désactivée");
        Check.Near(0.55, Share(counts, Polus), Tolerance, "part de Polus");
    }

    private static void UnknownPreviousMap()
    {
        var withoutPrevious = Count(PolusFavoured, lastMapId: null, avoidRepeat: true, seed: 12);
        Check.Near(0.55, Share(withoutPrevious, Polus), Tolerance, "Polus sans carte précédente");

        // Carte précédente à 0 % (elle n'est pas dans les candidates) : rien à écarter.
        var afterExcluded = Count(PolusFavoured, Airship, avoidRepeat: true, seed: 13);
        Check.Near(0.55, Share(afterExcluded, Polus), Tolerance, "Polus après une carte à 0 %");
    }

    private static void Deterministic()
    {
        var first = new Random(14);
        var second = new Random(14);
        for (var i = 0; i < 1000; i++)
        {
            Check.Equal(
                MapPicker.Pick(PolusFavoured, Skeld, true, first),
                MapPicker.Pick(PolusFavoured, Skeld, true, second),
                $"tirage {i}");
        }
    }

    /// <summary>Tirages indépendants, tous avec la même carte précédente.</summary>
    private static Dictionary<int, int> Count(
        IReadOnlyList<(int MapId, float Weight)> weights, int? lastMapId, bool avoidRepeat, int seed)
    {
        var random = new Random(seed);
        var counts = new Dictionary<int, int>();
        for (var i = 0; i < Draws; i++)
        {
            var picked = MapPicker.Pick(weights, lastMapId, avoidRepeat, random)
                ?? throw new InvalidOperationException("Aucune carte tirée.");
            counts[picked] = counts.GetValueOrDefault(picked) + 1;
        }

        return counts;
    }

    /// <summary>Parties enchaînées : la carte tirée devient la carte précédente du tirage suivant.</summary>
    private static Dictionary<int, int> Chain(
        IReadOnlyList<(int MapId, float Weight)> weights, bool avoidRepeat, int seed, out int repeats)
    {
        var random = new Random(seed);
        var counts = new Dictionary<int, int>();
        int? last = null;
        repeats = 0;
        for (var i = 0; i < Draws; i++)
        {
            var picked = MapPicker.Pick(weights, last, avoidRepeat, random)
                ?? throw new InvalidOperationException("Aucune carte tirée.");
            if (picked == last) repeats++;
            counts[picked] = counts.GetValueOrDefault(picked) + 1;
            last = picked;
        }

        return counts;
    }

    private static double Share(Dictionary<int, int> counts, int mapId) =>
        counts.GetValueOrDefault(mapId) / (double)Draws;
}
