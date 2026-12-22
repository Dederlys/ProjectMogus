using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Editions.Artistes;

namespace ProjetMogus.Tests;

/// <summary>Tas de feuilles du Ninja (version artistes) : le même chez tous, à parts égales entre les deux dispositions.</summary>
public static class LeafHeapRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Feuilles du Ninja : celui qui envoie la trace et ceux qui la reçoivent tirent le même tas", SameSeedForEveryone));
        tests.Add(("Feuilles du Ninja : dispositions B et D à parts égales", BothKindsEqually));
        tests.Add(("Feuilles du Ninja : 96 feuilles en couronne, 11 de plus éparpillées en D", LeafCounts));
        tests.Add(("Feuilles du Ninja : même graine, même tas ; autre graine, autre tas", Deterministic));
        tests.Add(("Feuilles du Ninja : feuilles rangées du fond vers l'avant, dans la couronne", OrderAndShape));
        tests.Add(("Feuilles du Ninja : relief, de 58 % au sol à 100 % en haut", Relief));
        tests.Add(("Feuilles du Ninja : le noir devient gris très sombre, le blanc et le vert restent", Tint));
    }

    // Ce que fait le réseau à une coordonnée (Reactor 2.5.1) : un pas entier sur 65535, arrondi vers le bas.
    private static float Received(float value)
    {
        var step = (ushort)(Math.Clamp((value + 50f) / 100f, 0f, 1f) * 65535f);
        return -50f + (100f * (step / 65535f));
    }

    private static void SameSeedForEveryone()
    {
        var dice = new Random(20261222);
        for (var i = 0; i < 20000; i++)
        {
            var x = (float)((dice.NextDouble() * 80.0) - 40.0);
            var y = (float)((dice.NextDouble() * 60.0) - 30.0);
            var sent = LeafHeapRules.Seed(x, y, sentFromHere: true);
            var received = LeafHeapRules.Seed(Received(x), Received(y), sentFromHere: false);
            Check.Equal(sent, received, $"Graine en ({x} ; {y})");
        }

        // Deux joueurs qui reçoivent la trace, l'un avec une erreur de calcul d'un cheveu : même graine.
        var there = Received(12.3456f);
        Check.Equal(
            LeafHeapRules.Seed(there, there, false),
            LeafHeapRules.Seed(MathF.BitIncrement(there), MathF.BitDecrement(there), false),
            "Graine à une erreur de calcul près");
    }

    private static void BothKindsEqually()
    {
        var rings = 0;
        const int Total = 4000;
        for (var i = 0; i < Total; i++)
        {
            // Un point sur dix le long d'une diagonale de la carte : des cases toutes différentes.
            var seed = LeafHeapRules.Seed(-30f + (i * 0.013f), -20f + (i * 0.011f), false);
            if (LeafHeapRules.Kind(seed) == LeafHeapKind.Ring) rings++;
        }

        Check.True(rings > Total * 0.45 && rings < Total * 0.55, $"Disposition B : {rings} sur {Total}");
    }

    private static void LeafCounts()
    {
        Check.Equal(96, LeafHeapRules.Layout(LeafHeapKind.Ring, 1).Count, "Disposition B");
        Check.Equal(107, LeafHeapRules.Layout(LeafHeapKind.BlownRing, 1).Count, "Disposition D");
    }

    private static void Deterministic()
    {
        var first = LeafHeapRules.Layout(LeafHeapKind.BlownRing, 42);
        var again = LeafHeapRules.Layout(LeafHeapKind.BlownRing, 42);
        Check.True(first.SequenceEqual(again), "Même graine : mêmes feuilles");

        var other = LeafHeapRules.Layout(LeafHeapKind.BlownRing, 43);
        Check.True(!first.SequenceEqual(other), "Autre graine : feuilles différentes");

        // Les différences d'une graine à l'autre restent petites : c'est le même tas, à peine bougé.
        var ring = LeafHeapRules.Layout(LeafHeapKind.Ring, 42).Sum(leaf => Math.Abs(leaf.X)) / 96f;
        var ringOther = LeafHeapRules.Layout(LeafHeapKind.Ring, 43).Sum(leaf => Math.Abs(leaf.X)) / 96f;
        Check.Near(ring, ringOther, 3.0, "Écart moyen au centre, d'une graine à l'autre");
    }

    private static void OrderAndShape()
    {
        var leaves = LeafHeapRules.Layout(LeafHeapKind.Ring, 7);
        for (var i = 1; i < leaves.Count; i++)
        {
            Check.True(leaves[i - 1].Y >= leaves[i].Y, $"Feuille {i} plus proche que la précédente");
        }

        foreach (var leaf in leaves)
        {
            // Couronne de rayon 60, large de 22 de chaque côté, écrasée en hauteur.
            var radius = Math.Sqrt((leaf.X * leaf.X) + ((leaf.Y / LeafHeapRules.RingSquash) * (leaf.Y / LeafHeapRules.RingSquash)));
            Check.True(radius >= 37.9 && radius <= 82.1, $"Feuille à {radius:0.0} du centre");
            Check.True(leaf.Lift >= 0f && leaf.Lift <= 15f, $"Feuille haute de {leaf.Lift:0.0}");
            Check.True(leaf.Image is 0 or 1, "Une des deux feuilles");
        }

        Check.Equal(48, leaves.Count(leaf => leaf.Image == 0), "Moitié de chaque feuille");
    }

    private static void Relief()
    {
        var leaves = LeafHeapRules.Layout(LeafHeapKind.BlownRing, 3);
        Check.True(leaves.All(leaf => leaf.Shade >= 0.58f - 0.0001f && leaf.Shade <= 1.0001f), "Clarté entre 58 % et 100 %");
        Check.True(leaves.Max(leaf => leaf.Shade) > 0.9f, "Des feuilles claires en haut du tas");
        Check.True(leaves.Min(leaf => leaf.Shade) < 0.7f, "Des feuilles sombres au sol");
    }

    private static void Tint()
    {
        Check.Equal((1f, 1f, 1f), LeafHeapRules.Tint(1f, 1f, 1f), "Trace blanche");
        Check.Equal((0.28f, 0.28f, 0.30f), LeafHeapRules.Tint(0f, 0f, 0f), "Trace noire");
        // Fin de vie : verte, partie du blanc ou du noir.
        Check.Equal(LeafHeapRules.Tint(0f, 1f, 0f), (0.28f, 1f, 0.30f), "Trace verte");
        // Même information dans les deux cas : clair et sombre restent distincts au départ.
        var (light, _, _) = LeafHeapRules.Tint(1f, 1f, 1f);
        var (dark, _, _) = LeafHeapRules.Tint(0f, 0f, 0f);
        Check.True(light - dark > 0.6f, "Clair et sombre bien séparés");
    }
}
