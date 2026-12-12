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
        tests.Add(("Pyromane : allume si le dernier non-arrosé est mort en pleine manche, même sans le savoir", CanIgniteAfterUnknownDeath));
        tests.Add(("Pyromane : bandeau, morts repris seulement en réunion, à l'élimination et juste après", RefreshesKnownDead));
        tests.Add(("Pyromane : bandeau, arrosé clair, non arrosé atténué, mort ou parti tout noir", IconState));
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

    // Partie à 5 : 1, 2 et 3 arrosés, 4 non arrosé. Le 4 est tué en pleine manche : le bandeau
    // le montre encore vivant (atténué) jusqu'à la réunion, mais l'allumage est déjà permis.
    private static void CanIgniteAfterUnknownDeath()
    {
        var doused = new HashSet<int> { 1, 2, 3 };
        Check.True(!ArsonistRules.CanIgnite(new[] { 1, 2, 3, 4 }, doused), "Le 4 vivant bloque l'allumage");
        Check.True(ArsonistRules.CanIgnite(new[] { 1, 2, 3 }, doused), "Le 4 mort en pleine manche : allumage permis");
        Check.Equal(DouseIconState.NotDoused, ArsonistRules.IconState(knownDead: false, disconnected: false, doused: false),
            "Le bandeau ne trahit pas cette mort avant la réunion");
    }

    private static void RefreshesKnownDead()
    {
        Check.True(ArsonistRules.RefreshesKnownDead(inMeetingOrExile: true, wasInMeetingOrExile: false), "Début de réunion");
        Check.True(ArsonistRules.RefreshesKnownDead(inMeetingOrExile: true, wasInMeetingOrExile: true), "Pendant la réunion ou l'élimination");
        Check.True(ArsonistRules.RefreshesKnownDead(inMeetingOrExile: false, wasInMeetingOrExile: true), "Première image après l'élimination");
        Check.True(!ArsonistRules.RefreshesKnownDead(inMeetingOrExile: false, wasInMeetingOrExile: false), "En pleine manche : figé");
    }

    private static void IconState()
    {
        Check.Equal(DouseIconState.Doused, ArsonistRules.IconState(knownDead: false, disconnected: false, doused: true), "Arrosé");
        Check.Equal(DouseIconState.NotDoused, ArsonistRules.IconState(knownDead: false, disconnected: false, doused: false), "Non arrosé");
        Check.Equal(DouseIconState.Dead, ArsonistRules.IconState(knownDead: true, disconnected: false, doused: true), "Mort connu, même arrosé");
        Check.Equal(DouseIconState.Dead, ArsonistRules.IconState(knownDead: false, disconnected: true, doused: false), "Parti : sombre tout de suite");
        Check.True(ArsonistRules.Brightness(DouseIconState.Doused) > ArsonistRules.Brightness(DouseIconState.NotDoused)
                   && ArsonistRules.Brightness(DouseIconState.NotDoused) > ArsonistRules.Brightness(DouseIconState.Dead),
            "Trois luminosités dans l'ordre");
        Check.Near(0, ArsonistRules.Brightness(DouseIconState.Dead), 0.0001, "Mort : tout noir, pour ne pas le confondre avec un non-arrosé");
        Check.Near(0, ArsonistRules.Brightness(ArsonistRules.IconState(knownDead: true, disconnected: false, doused: true)), 0.0001, "Mort et arrosé : noir, le mort passe avant l'arrosé");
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
