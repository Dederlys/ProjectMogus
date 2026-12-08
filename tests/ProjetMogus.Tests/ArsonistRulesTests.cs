using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Arsonist;

namespace ProjetMogus.Tests;

/// <summary>Pyromane : qui il peut arroser, quand l'arrosage est annulé, quand il peut allumer, sa victoire.</summary>
public static class ArsonistRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Pyromane : arrose un autre joueur vivant pas encore arrosé", CanDouse));
        tests.Add(("Pyromane : arrosage annulé si la cible s'éloigne, meurt, ou si une réunion commence", DouseContinues));
        tests.Add(("Pyromane : allume quand tous les autres vivants sont arrosés ; les morts ne comptent pas", CanIgnite));
        tests.Add(("Pyromane : pas de délai après le dernier arrosage, délai normal sinon", CooldownAfterDouse));
        tests.Add(("Pyromane : victoire valable pour un seul gagnant, le Pyromane", IsValidWin));
    }

    private static void CanDouse()
    {
        Check.True(ArsonistRules.CanDouse(targetIsAlive: true, alreadyDoused: false, targetIsSelf: false), "Cas normal");
        Check.True(!ArsonistRules.CanDouse(targetIsAlive: false, alreadyDoused: false, targetIsSelf: false), "Cible morte");
        Check.True(!ArsonistRules.CanDouse(targetIsAlive: true, alreadyDoused: true, targetIsSelf: false), "Déjà arrosé");
        Check.True(!ArsonistRules.CanDouse(targetIsAlive: true, alreadyDoused: false, targetIsSelf: true), "Soi-même");
    }

    private static void DouseContinues()
    {
        Check.True(ArsonistRules.DouseContinues(targetInRange: true, targetIsAlive: true, inMeeting: false), "Cible proche et vivante");
        Check.True(!ArsonistRules.DouseContinues(targetInRange: false, targetIsAlive: true, inMeeting: false), "Cible éloignée");
        Check.True(!ArsonistRules.DouseContinues(targetInRange: true, targetIsAlive: false, inMeeting: false), "Cible morte");
        Check.True(!ArsonistRules.DouseContinues(targetInRange: true, targetIsAlive: true, inMeeting: true), "Réunion");
    }

    private static void CanIgnite()
    {
        var doused = new HashSet<int> { 1, 2, 9 };
        Check.Equal(1, ArsonistRules.Remaining(new[] { 1, 2, 3 }, doused), "Un vivant reste à arroser");
        Check.True(!ArsonistRules.CanIgnite(new[] { 1, 2, 3 }, doused), "Il reste un vivant non arrosé");
        Check.True(ArsonistRules.CanIgnite(new[] { 1, 2 }, doused), "Tous les vivants arrosés (le 9, mort, ne compte pas)");
        Check.True(ArsonistRules.CanIgnite(new[] { 2 }, doused), "Le non-arrosé est mort : il ne bloque plus");
        Check.True(!ArsonistRules.CanIgnite(new[] { 4 }, new HashSet<int>()), "Personne d'arrosé");
        Check.True(ArsonistRules.CanIgnite(Array.Empty<int>(), new HashSet<int>()), "Plus aucun autre vivant (comme dans le mod d'origine)");
    }

    private static void CooldownAfterDouse()
    {
        Check.Near(0, ArsonistRules.CooldownAfterDouse(everyoneDoused: true, cooldown: 12.5f), 0.001, "Dernier arrosage");
        Check.Near(12.5, ArsonistRules.CooldownAfterDouse(everyoneDoused: false, cooldown: 12.5f), 0.001, "Il en reste");
    }

    private static void IsValidWin()
    {
        Check.True(ArsonistRules.IsValidWin(winnerCount: 1, winnerIsArsonist: true), "Le Pyromane seul");
        Check.True(!ArsonistRules.IsValidWin(winnerCount: 1, winnerIsArsonist: false), "Un autre joueur");
        Check.True(!ArsonistRules.IsValidWin(winnerCount: 2, winnerIsArsonist: true), "Deux gagnants");
        Check.True(!ArsonistRules.IsValidWin(winnerCount: 0, winnerIsArsonist: false), "Aucun gagnant");
    }
}
