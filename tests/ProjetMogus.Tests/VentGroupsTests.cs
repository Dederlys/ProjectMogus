using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.Maps.Layout;

namespace ProjetMogus.Tests;

/// <summary>Réseaux d'évents : groupes qui communiquent, ajout de liens, plan de The Skeld.</summary>
public static class VentGroupsTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Évents : deux réseaux séparés ont deux groupes", TwoNetworks));
        tests.Add(("Évents : un lien à sens unique suffit à réunir deux évents", OneWayLink));
        tests.Add(("Évents : un évent sans lien est à part", AloneVent));
        tests.Add(("Évents : un lien ajouté prend une sortie libre de chaque côté", AddedLinkUsesFreeExits));
        tests.Add(("Évents : un lien sans sortie libre est refusé en entier", FullVentRefusesLink));
        tests.Add(("Évents : un lien déjà présent ou impossible ne change rien", ExistingOrInvalidLink));
        tests.Add(("Évents : un lien à sens unique est complété dans l'autre sens", OneWayLinkIsCompleted));
        tests.Add(("Évents de The Skeld : tous les liens ajoutés tiennent en trois sorties", SkeldPlanFits));
        tests.Add(("Évents de The Skeld : deux réseaux de sept évents, gauche et droite", SkeldPlanMakesTwoNetworks));
    }

    private static void TwoNetworks()
    {
        var groups = VentGroups.Components(5, new[] { (0, 1), (1, 2), (3, 4) });
        Check.Equal("0 0 0 1 1", string.Join(" ", groups), "Groupes");
    }

    private static void OneWayLink()
    {
        var groups = VentGroups.Components(3, new[] { (2, 0) });
        Check.Equal(groups[0], groups[2], "Groupe des deux évents reliés");
        Check.Equal(VentGroups.Alone, groups[1], "Groupe de l'évent restant");
    }

    private static void AloneVent()
    {
        var groups = VentGroups.Components(2, new[] { (0, 0), (1, -1) });
        Check.Equal($"{VentGroups.Alone} {VentGroups.Alone}", string.Join(" ", groups), "Groupes");
    }

    private static void AddedLinkUsesFreeExits()
    {
        // 0 et 1 déjà reliés ; on relie 1 et 2.
        var exits = new[] { new[] { 1, -1, -1 }, new[] { 0, -1, -1 }, new[] { -1, -1, -1 } };
        var results = VentGroups.AddLinks(exits, new[] { (1, 2) });
        Check.Equal(VentGroups.LinkResult.Added, results[0], "Résultat");
        Check.Equal("1 -1 -1 | 0 2 -1 | 1 -1 -1", Show(exits), "Sorties");
    }

    private static void FullVentRefusesLink()
    {
        // L'évent 0 a déjà ses trois sorties : le lien 0-4 ne doit rien changer, même côté 4.
        var exits = new[]
        {
            new[] { 1, 2, 3 }, new[] { 0, -1, -1 }, new[] { 0, -1, -1 }, new[] { 0, -1, -1 }, new[] { -1, -1, -1 },
        };
        var results = VentGroups.AddLinks(exits, new[] { (0, 4), (4, 1) });
        Check.Equal(VentGroups.LinkResult.NoFreeExit, results[0], "Lien vers l'évent plein");
        Check.Equal(VentGroups.LinkResult.Added, results[1], "Lien suivant");
        Check.Equal("1 2 3 | 0 4 -1 | 0 -1 -1 | 0 -1 -1 | 1 -1 -1", Show(exits), "Sorties");
    }

    private static void ExistingOrInvalidLink()
    {
        var exits = new[] { new[] { 1, -1, -1 }, new[] { 0, -1, -1 } };
        var results = VentGroups.AddLinks(exits, new[] { (0, 1), (0, 0), (0, 5), (-1, 1) });
        Check.Equal("AlreadyLinked Invalid Invalid Invalid", string.Join(" ", results), "Résultats");
        Check.Equal("1 -1 -1 | 0 -1 -1", Show(exits), "Sorties");
    }

    private static void OneWayLinkIsCompleted()
    {
        var exits = new[] { new[] { -1, 1, -1 }, new[] { -1, -1, -1 } };
        var results = VentGroups.AddLinks(exits, new[] { (0, 1) });
        Check.Equal(VentGroups.LinkResult.Added, results[0], "Résultat");
        Check.Equal("-1 1 -1 | 0 -1 -1", Show(exits), "Sorties");
    }

    private static void SkeldPlanFits()
    {
        var (names, exits, results) = BuildSkeld();
        for (var i = 0; i < results.Length; i++)
        {
            var (a, b) = SkeldVentPlan.Added[i];
            Check.Equal(VentGroups.LinkResult.Added, results[i], $"Lien ajouté {a} - {b}");
        }

        Check.Equal(14, names.Count, "Nombre d'évents de The Skeld");
        // Chaque lien demandé doit exister dans les deux sens.
        foreach (var (a, b) in SkeldVentPlan.Original.Concat(SkeldVentPlan.Added))
        {
            Check.True(exits[names.IndexOf(a)].Contains(names.IndexOf(b)), $"{a} doit mener à {b}.");
            Check.True(exits[names.IndexOf(b)].Contains(names.IndexOf(a)), $"{b} doit mener à {a}.");
        }
    }

    private static void SkeldPlanMakesTwoNetworks()
    {
        var (names, exits, _) = BuildSkeld();
        var links = new List<(int, int)>();
        for (var i = 0; i < exits.Length; i++) links.AddRange(exits[i].Select(exit => (i, exit)));
        var groups = VentGroups.Components(names.Count, links);

        var left = new[] { "UpperReactorVent", "ReactorVent", "LEngineVent", "REngineVent", "SecurityVent", "MedVent", "ElecVent" };
        var right = new[] { "AdminVent", "CafeVent", "WeaponsVent", "BigYVent", "ShieldsVent", "NavVentNorth", "NavVentSouth" };
        var leftGroup = groups[names.IndexOf(left[0])];
        var rightGroup = groups[names.IndexOf(right[0])];
        Check.True(leftGroup != rightGroup, "Les réseaux gauche et droit doivent rester séparés.");
        foreach (var name in left) Check.Equal(leftGroup, groups[names.IndexOf(name)], $"Réseau de {name}");
        foreach (var name in right) Check.Equal(rightGroup, groups[names.IndexOf(name)], $"Réseau de {name}");
    }

    /// <summary>Réseau d'origine de The Skeld, puis les liens ajoutés par l'option.</summary>
    private static (List<string> Names, int[][] Exits, VentGroups.LinkResult[] Results) BuildSkeld()
    {
        var names = SkeldVentPlan.Original.SelectMany(link => new[] { link.A, link.B }).Distinct().ToList();
        var exits = names.Select(_ => new[] { VentGroups.Free, VentGroups.Free, VentGroups.Free }).ToArray();

        var original = VentGroups.AddLinks(exits, SkeldVentPlan.Original.Select(link => (names.IndexOf(link.A), names.IndexOf(link.B))).ToList());
        Check.True(original.All(result => result == VentGroups.LinkResult.Added), "Les liens d'origine doivent tenir en trois sorties.");

        var results = VentGroups.AddLinks(exits, SkeldVentPlan.Added.Select(link => (names.IndexOf(link.A), names.IndexOf(link.B))).ToList());
        return (names, exits, results);
    }

    private static string Show(int[][] exits) => string.Join(" | ", exits.Select(slots => string.Join(" ", slots)));
}
