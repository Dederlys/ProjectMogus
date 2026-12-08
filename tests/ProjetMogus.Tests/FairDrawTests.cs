using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.Roles.Distribution;

namespace ProjetMogus.Tests;

/// <summary>Partage équitable par tours : modificateurs, et rôles à 100 % réglés en plusieurs exemplaires.</summary>
public static class FairDrawTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Partage par tours : un exemplaire de chaque avant un deuxième", Rounds));
        tests.Add(("Modificateurs : tous à 15 et 100 %, partagés à un près (séance du 8 décembre)", EvenShares));
        tests.Add(("Modificateurs : moins de joueurs que de modificateurs, chacun sort à son tour, ceux à 100 % d'abord", FewPlayers));
        tests.Add(("Modificateurs : la chance de chaque exemplaire est respectée", Chances));
        tests.Add(("Modificateurs : nombre 0, chance 0 ou joueur refusé, jamais donné", NeverGiven));
        tests.Add(("Tirage par camp : un rôle à 100 % réglé sur 15 ne prend pas la place des autres", RolesShare));
    }

    private static void Rounds()
    {
        var random = new Random(1);
        for (var i = 0; i < 200; i++)
        {
            var order = FairRounds.Order(new[] { 3, 1, 0, 2 }, _ => true, random.Next);
            Check.Equal("0,1,3", Sorted(order.Take(3)), "Premier tour : un de chaque");
            Check.Equal("0,3", Sorted(order.Skip(3).Take(2)), "Deuxième tour : ceux qui en ont au moins deux");
            Check.Equal("0", Sorted(order.Skip(5)), "Troisième tour : le dernier");
        }
    }

    // Réglages exacts de la partie où seul Sanglant est sorti : 10 joueurs, dont un couple.
    private static void EvenShares()
    {
        var modifiers = new[] { Modifier("Appât", 15, 100), Modifier("Sanglant", 15, 100), Modifier("Caméléon", 15, 100), Modifier("Départage", 1, 100) };
        var random = new Random(2);
        var extra = new int[3];
        for (var i = 0; i < 300; i++)
        {
            var given = ModifierDrawRules.Draw(modifiers, Players(10), (_, player) => player is not (2 or 6), random.Next, new List<string>());
            Check.Equal(8, given.Count, "Les 8 joueurs hors du couple en ont un");
            Check.Equal(8, given.Select(pair => pair.Player).Distinct().Count(), "Un seul par joueur");
            Check.True(given.All(pair => pair.Player is not (2 or 6)), "Rien pour les amoureux");

            var counts = Enumerable.Range(0, 4).Select(index => given.Count(pair => pair.Modifier == index)).ToArray();
            Check.Equal(1, counts[3], "Départage, réglé sur 1");
            Check.Equal("2,2,3", Sorted(counts.Take(3)), "Les trois autres à un près");
            extra[Array.IndexOf(counts, 3)]++;
        }

        Check.True(extra.All(count => count > 50), $"Le troisième exemplaire change de modificateur ({string.Join(", ", extra)})");
    }

    private static void FewPlayers()
    {
        var modifiers = new[] { Modifier("Appât", 15, 100), Modifier("Sanglant", 15, 100), Modifier("Caméléon", 15, 100), Modifier("Départage", 1, 90) };
        var random = new Random(3);
        var seen = new HashSet<int>();
        for (var i = 0; i < 200; i++)
        {
            var given = ModifierDrawRules.Draw(modifiers, Players(2), (_, _) => true, random.Next, new List<string>());
            Check.Equal(2, given.Select(pair => pair.Modifier).Distinct().Count(), "Deux modificateurs différents");
            Check.True(given.All(pair => pair.Modifier != 3), "Celui à 90 % ne passe pas devant ceux à 100 %");
            seen.UnionWith(given.Select(pair => pair.Modifier));
        }

        Check.Equal(3, seen.Count, "Chacun des trois à 100 % sort au moins une fois");
    }

    private static void Chances()
    {
        // Le deuxième est réglé sur 15 et 100 % : il ne doit pas priver le premier de sa chance.
        var modifiers = new[] { Modifier("Appât", 1, 30), Modifier("Sanglant", 15, 100) };
        var random = new Random(4);
        var bait = 0;
        const int Draws = 20000;
        for (var i = 0; i < Draws; i++)
        {
            bait += ModifierDrawRules.Draw(modifiers, Players(8), (_, _) => true, random.Next, new List<string>()).Count(pair => pair.Modifier == 0);
        }

        var share = (double)bait / Draws;
        Check.True(Math.Abs(share - 0.30) < 0.02, $"Appât à 30 % : environ 30 % des parties, obtenu {share:P1}");
    }

    private static void NeverGiven()
    {
        var journal = new List<string>();
        var modifiers = new[] { Modifier("Appât", 0, 100), Modifier("Sanglant", 15, 0), Modifier("Caméléon", 15, 100) };
        var given = ModifierDrawRules.Draw(modifiers, Players(5), (index, player) => index != 2 || player == 4, new Random(5).Next, journal);
        Check.Equal(1, given.Count, "Un seul joueur possible");
        Check.Equal((4, 2), given[0], "Le joueur permis, avec le Caméléon");
        Check.True(journal.Any(line => line.StartsWith("Appât") && line.EndsWith("jamais tiré")), "Le journal dit pourquoi l'Appât ne sort pas");
        Check.Equal(0, ModifierDrawRules.Draw(modifiers, Players(0), (_, _) => true, new Random(6).Next, journal).Count, "Aucun joueur");
    }

    private static void RolesShare()
    {
        var roles = new[]
        {
            new DrawableRole(10, "Ingénieur du jeu", RoleCamp.Crewmate, 15, 100), new DrawableRole(11, "Shérif", RoleCamp.Crewmate, 1, 100),
            new DrawableRole(12, "Maire", RoleCamp.Crewmate, 1, 100),
        };
        var random = new Random(7);
        var withoutEngineer = 0;
        for (var i = 0; i < 300; i++)
        {
            var drawn = RoleDistributionRules.DrawCamp("Équipier", roles, 4, random.Next, new List<string>());
            Check.Equal("10,10,11,12", Sorted(drawn), "Un de chaque, puis le reste à celui qui en a encore");

            var two = RoleDistributionRules.DrawCamp("Équipier", roles, 2, random.Next, new List<string>());
            Check.Equal(2, two.Distinct().Count(), "Deux places : deux rôles différents");
            if (!two.Contains(10)) withoutEngineer++;
        }

        Check.True(withoutEngineer is > 60 and < 140, $"À deux places, chaque rôle est écarté une fois sur trois (obtenu {withoutEngineer} sur 300)");
    }

    private static DrawableModifier Modifier(string name, int amount, int chance) => new(name, amount, chance);

    private static List<int> Players(int count) => Enumerable.Range(0, count).ToList();

    private static string Sorted(IEnumerable<int> values) => string.Join(",", values.OrderBy(value => value));
}
