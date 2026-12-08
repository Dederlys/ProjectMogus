using System;
using System.Collections.Generic;
using System.Linq;
using ProjetMogus.Features.Tasks;

namespace ProjetMogus.Tests;

/// <summary>Limite du jeu sur la tâche Scan : quand le mod la lève, et ce que cela change.</summary>
public static class ScanLimitRuleTests
{
    private const int Scan = 0;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Scan : limite du jeu levée avec les réglages de tâches du mod ou le scan à plusieurs", Decision));
        tests.Add(("Scan : 30 courtes, un seul joueur servi avec la limite du jeu, tous servis sans elle", Distribution));
    }

    private static void Decision()
    {
        Check.True(ScanLimitRule.ShouldLift(visualTasks: false, modTaskCounts: true, scanTogether: false), "Nombres de tâches du mod : levée");
        Check.True(ScanLimitRule.ShouldLift(visualTasks: false, modTaskCounts: false, scanTogether: true), "Scan à plusieurs : levée");
        Check.True(!ScanLimitRule.ShouldLift(visualTasks: false, modTaskCounts: false, scanTogether: false), "Aucun réglage du mod : jeu inchangé");
        Check.True(!ScanLimitRule.ShouldLift(visualTasks: true, modTaskCounts: true, scanTogether: true), "Tâches visuelles : le jeu n'a pas de limite à lever");
        Check.True(ScanLimitRule.WasLifted(ScanLimitRule.LiftedCount + 15 * 30), "Le compteur reste négatif, même avec 30 scans pour 15 joueurs");
        Check.True(!ScanLimitRule.WasLifted(3), "Compteur du jeu à 3 : pas levée");
    }

    private static void Distribution()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var limited = Distribute(0, new Random(seed));
            Check.True(limited.SequenceEqual(new[] { 3, 0, 0, 0 }) || limited.SequenceEqual(new[] { 2, 1, 0, 0 }),
                $"Avec la limite : trois scans, pris par les premiers servis ; obtenu {string.Join(", ", limited)}");

            var lifted = Distribute(ScanLimitRule.LiftedCount, new Random(seed));
            Check.True(lifted.All(count => count >= 2), $"Sans la limite : au moins deux scans chacun ; obtenu {string.Join(", ", lifted)}");
        }
    }

    // Distribution des courtes par le jeu (ShipStatus.AddTasksFromList, tâches visuelles
    // désactivées), relue dans son code natif : 4 joueurs, 30 courtes, 12 sortes de tâche.
    private static int[] Distribute(int numScans, Random random)
    {
        var unused = Enumerable.Range(0, 12).OrderBy(_ => random.Next()).ToList();
        var start = 0;
        var scans = new int[4];
        for (var player = 0; player < scans.Length; player++)
        {
            var used = new HashSet<int>();
            for (var given = 0; given < 30;)
            {
                if (start >= unused.Count)
                {
                    start = 0;
                    unused = unused.OrderBy(_ => random.Next()).ToList();
                    if (unused.All(used.Contains)) used.Clear();
                }

                var task = unused[start++];
                if (!used.Add(task)) continue;

                given++;
                if (task != Scan) continue;

                scans[player]++;
                if (numScans++ > 1) unused.Remove(task);
            }
        }

        return scans;
    }
}
