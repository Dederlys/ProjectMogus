using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.BountyHunter;

namespace ProjetMogus.Tests;

/// <summary>Chasseur de primes : choix de la prime, délais de meurtre, affichage.</summary>
public static class BountyRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Chasseur de primes : nouvelle prime s'il n'y en a pas, si elle n'est plus valable ou si le temps est écoulé", NeedsNewTarget));
        tests.Add(("Chasseur de primes : la prime en cours est évitée tant qu'il reste quelqu'un d'autre", PickAvoidsCurrent));
        tests.Add(("Chasseur de primes : sans joueur possible, pas de prime et pas de plantage", PickNobody));
        tests.Add(("Chasseur de primes : le tirage couvre tous les joueurs possibles", PickCoversEveryone));
        tests.Add(("Chasseur de primes : délai court après la prime, délai du lobby plus pénalité sinon", KillCooldown));
        tests.Add(("Chasseur de primes : le plafond du délai inclut la pénalité et ne coupe pas un délai en cours", KillTimerCeiling));
        tests.Add(("Chasseur de primes : prime affichée chez le Chasseur vivant, hors réunion", ShowsBounty));
    }

    private static void NeedsNewTarget()
    {
        Check.True(BountyRules.NeedsNewTarget(hasTarget: false, targetStillEligible: false, timeLeft: 30f), "Pas de prime");
        Check.True(BountyRules.NeedsNewTarget(hasTarget: true, targetStillEligible: false, timeLeft: 30f), "Prime morte ou partie");
        Check.True(BountyRules.NeedsNewTarget(hasTarget: true, targetStillEligible: true, timeLeft: 0f), "Temps écoulé");
        Check.True(!BountyRules.NeedsNewTarget(hasTarget: true, targetStillEligible: true, timeLeft: 0.1f), "Prime valable, temps restant");
    }

    private static void PickAvoidsCurrent()
    {
        var eligible = new[] { 2, 5, 7 };
        for (var index = 0; index < 2; index++)
        {
            var picked = BountyRules.PickTarget(eligible, current: 5, _ => index);
            Check.True(picked.HasValue && picked.Value != 5, $"Tirage {index} : la prime en cours n'est pas reprise");
        }

        Check.Equal<int?>(5, BountyRules.PickTarget(new[] { 5 }, current: 5, _ => 0), "Seule la prime en cours reste : on la garde");
        Check.Equal<int?>(7, BountyRules.PickTarget(eligible, current: null, _ => 99), "Indice hors bornes ramené au dernier");
        Check.Equal<int?>(2, BountyRules.PickTarget(eligible, current: null, _ => -3), "Indice négatif ramené au premier");
    }

    private static void PickNobody()
    {
        Check.Equal<int?>(null, BountyRules.PickTarget(Array.Empty<int>(), current: null, _ => 0), "Personne, sans prime");
        Check.Equal<int?>(null, BountyRules.PickTarget(Array.Empty<int>(), current: 4, _ => 0), "Personne, prime disparue");
    }

    private static void PickCoversEveryone()
    {
        var dice = new Random(1234);
        var eligible = new[] { 1, 2, 3, 4, 6 };
        var seen = new HashSet<int>();
        for (var draw = 0; draw < 500; draw++)
        {
            var picked = BountyRules.PickTarget(eligible, current: 3, count => dice.Next(count));
            Check.True(picked.HasValue, "Toujours une prime");
            seen.Add(picked!.Value);
        }

        Check.Equal("1, 2, 4, 6", string.Join(", ", Sorted(seen)), "Tous sauf la prime en cours");
    }

    private static void KillCooldown()
    {
        // Partie du 9 décembre : Test 2 (2) était la prime ; quand le délai est réglé, la prime est déjà Test 7 (7).
        Check.True(BountyRules.KilledBounty(bountyAtMurder: 2, bountyNow: 7, victim: 2), "Prime tuée, déjà remplacée quand le délai est réglé");
        Check.True(BountyRules.KilledBounty(bountyAtMurder: null, bountyNow: 2, victim: 2), "Prime tuée, encore désignée");
        Check.True(!BountyRules.KilledBounty(bountyAtMurder: null, bountyNow: 7, victim: 2), "Un autre joueur tué");
        Check.True(!BountyRules.KilledBounty(bountyAtMurder: null, bountyNow: null, victim: 2), "Aucune prime");

        Check.Near(2.5, BountyRules.KillCooldown(killedBounty: true, lobbyCooldown: 30f, bountyCooldown: 2.5f, punishment: 15f), 0.001, "Prime tuée");
        Check.Near(45, BountyRules.KillCooldown(killedBounty: false, lobbyCooldown: 30f, bountyCooldown: 2.5f, punishment: 15f), 0.001, "Autre joueur tué");
        Check.Near(30, BountyRules.KillCooldown(killedBounty: false, lobbyCooldown: 30f, bountyCooldown: 2.5f, punishment: 0f), 0.001, "Sans pénalité");
        Check.Near(0, BountyRules.KillCooldown(killedBounty: true, lobbyCooldown: 30f, bountyCooldown: 0f, punishment: 15f), 0.001, "Délai nul après la prime");
    }

    private static void KillTimerCeiling()
    {
        Check.Near(45, BountyRules.KillTimerCeiling(lobbyCooldown: 30f, punishment: 15f, currentTimer: 10f), 0.001, "Lobby plus pénalité");
        Check.Near(30, BountyRules.KillTimerCeiling(lobbyCooldown: 30f, punishment: 0f, currentTimer: 10f), 0.001, "Sans pénalité : comme le jeu");
        Check.Near(50, BountyRules.KillTimerCeiling(lobbyCooldown: 30f, punishment: 15f, currentTimer: 50f), 0.001, "Délai en cours plus long : conservé");
    }

    private static void ShowsBounty()
    {
        Check.True(BountyRules.ShowsBounty(localIsBountyHunter: true, localIsAlive: true, inMeeting: false), "Chasseur vivant en partie");
        Check.True(!BountyRules.ShowsBounty(localIsBountyHunter: false, localIsAlive: true, inMeeting: false), "Pas le Chasseur");
        Check.True(!BountyRules.ShowsBounty(localIsBountyHunter: true, localIsAlive: false, inMeeting: false), "Chasseur mort");
        Check.True(!BountyRules.ShowsBounty(localIsBountyHunter: true, localIsAlive: true, inMeeting: true), "En réunion");
    }

    private static List<int> Sorted(IEnumerable<int> values)
    {
        var list = new List<int>(values);
        list.Sort();
        return list;
    }
}
