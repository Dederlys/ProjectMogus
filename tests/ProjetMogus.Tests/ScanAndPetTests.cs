using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.Misc;
using ProjetMogus.Features.Tasks;

namespace ProjetMogus.Tests;

/// <summary>Position aléatoire sur le scanner et règle des familiers des morts.</summary>
public static class ScanAndPetTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Scan : la position tirée reste sur le scanner", SpotStaysInsideTheEllipse));
        tests.Add(("Scan : la position tirée n'est pas toujours au centre et couvre tout le scanner", SpotCoversThePad));
        tests.Add(("Familiers : cachés aux vivants, pour un mort, après une réunion, option active", DeadPetRuleTable));
        tests.Add(("Familiers : sans joueur relié ou avec un joueur mort, c'est celui d'un mort", DeadPetOwnerTable));
    }

    private static void SpotStaysInsideTheEllipse()
    {
        var random = new Random(1);
        for (var i = 0; i < 5000; i++)
        {
            var (x, y) = ScanSpot.Pick(random, ScanSpot.RadiusX, ScanSpot.RadiusY);
            var inside = (x / ScanSpot.RadiusX) * (x / ScanSpot.RadiusX) + (y / ScanSpot.RadiusY) * (y / ScanSpot.RadiusY);
            Check.True(inside <= 1.0001, $"Tirage {i} hors du scanner : ({x}, {y}).");
        }
    }

    private static void SpotCoversThePad()
    {
        var random = new Random(2);
        var spots = Enumerable.Range(0, 4000).Select(_ => ScanSpot.Pick(random, 1f, 1f)).ToList();

        // Les quatre quarts du scanner sont servis à peu près également.
        foreach (var (signX, signY) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
        {
            var share = spots.Count(spot => Math.Sign(spot.X) == signX && Math.Sign(spot.Y) == signY) / (double)spots.Count;
            Check.Near(0.25, share, 0.03, $"Part du quart ({signX}, {signY})");
        }

        // Répartition uniforme : un quart des points seulement dans la moitié centrale du rayon.
        var nearCenter = spots.Count(spot => spot.X * spot.X + spot.Y * spot.Y <= 0.25) / (double)spots.Count;
        Check.Near(0.25, nearCenter, 0.03, "Part des points proches du centre");
    }

    private static void DeadPetRuleTable()
    {
        Check.True(DeadPetRule.IsHidden(optionEnabled: true, viewerIsDead: false, ownerIsDead: true, meetingSinceDeath: true), "Vivant qui regarde le familier d'un mort, après une réunion : caché.");
        Check.True(!DeadPetRule.IsHidden(optionEnabled: true, viewerIsDead: false, ownerIsDead: true, meetingSinceDeath: false), "Avant la réunion suivante, le familier du mort reste visible.");
        Check.True(!DeadPetRule.IsHidden(optionEnabled: true, viewerIsDead: true, ownerIsDead: true, meetingSinceDeath: true), "Un fantôme voit le familier d'un mort.");
        Check.True(!DeadPetRule.IsHidden(optionEnabled: true, viewerIsDead: false, ownerIsDead: false, meetingSinceDeath: true), "Le familier d'un vivant reste visible.");
        Check.True(!DeadPetRule.IsHidden(optionEnabled: true, viewerIsDead: true, ownerIsDead: false, meetingSinceDeath: false), "Un fantôme voit le familier d'un vivant.");
        Check.True(!DeadPetRule.IsHidden(optionEnabled: false, viewerIsDead: false, ownerIsDead: true, meetingSinceDeath: true), "Option coupée : rien n'est caché.");
    }

    // Séance du 19 décembre 2026 : le familier resté sur place n'est plus relié à son joueur.
    private static void DeadPetOwnerTable()
    {
        Check.True(DeadPetRule.BelongsToDead(hasOwner: false, ownerIsDead: false), "Familier sans joueur relié : celui d'un mort, resté sur place.");
        Check.True(DeadPetRule.BelongsToDead(hasOwner: true, ownerIsDead: true), "Familier qui suit un fantôme : celui d'un mort.");
        Check.True(!DeadPetRule.BelongsToDead(hasOwner: true, ownerIsDead: false), "Familier d'un joueur vivant.");
    }
}