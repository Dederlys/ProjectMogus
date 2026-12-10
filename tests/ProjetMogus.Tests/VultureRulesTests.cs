using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Vulture;

namespace ProjetMogus.Tests;

/// <summary>Vautour : quand il peut manger, quand il a gagné, flèches, victoire annoncée.</summary>
public static class VultureRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Vautour : mange un corps à portée s'il peut bouger, pas à travers un mur", CanEat));
        tests.Add(("Vautour : gagne vivant, au nombre de corps demandé", HasWon));
        tests.Add(("Vautour : compteur du bouton, corps restant à manger, jamais sous zéro", CorpsesLeft));
        tests.Add(("Vautour : flèches selon le réglage, chez lui, vivant, hors réunion ; victoire valable pour lui seul", ArrowsAndWin));
    }

    private static void CanEat()
    {
        Check.True(VultureRules.CanEat(bodyInRange: true, canMove: true), "Cas normal");
        Check.True(!VultureRules.CanEat(bodyInRange: false, canMove: true), "Pas de corps à portée");
        Check.True(!VultureRules.CanEat(bodyInRange: true, canMove: false), "Ne peut pas bouger");
        Check.True(VultureRules.InReach(distance: 1f, radius: 2f, wallBetween: false), "Corps dans le rayon, rien entre eux");
        Check.True(VultureRules.InReach(distance: 2f, radius: 2f, wallBetween: false), "Corps juste au bord du rayon");
        Check.True(!VultureRules.InReach(distance: 1f, radius: 2f, wallBetween: true), "Corps derrière un mur");
        Check.True(!VultureRules.InReach(distance: 2.5f, radius: 2f, wallBetween: false), "Corps trop loin");
    }

    private static void CorpsesLeft()
    {
        Check.Equal(4, VultureRules.CorpsesLeft(eaten: 0, needed: 4), "Début de partie");
        Check.Equal(1, VultureRules.CorpsesLeft(eaten: 3, needed: 4), "Plus qu'un");
        Check.Equal(0, VultureRules.CorpsesLeft(eaten: 4, needed: 4), "Zéro : il a gagné");
        Check.Equal(0, VultureRules.CorpsesLeft(eaten: 5, needed: 4), "Jamais sous zéro");
    }

    private static void HasWon()
    {
        Check.True(!VultureRules.HasWon(eaten: 3, needed: 4, vultureIsAlive: true), "Pas encore assez");
        Check.True(VultureRules.HasWon(eaten: 4, needed: 4, vultureIsAlive: true), "Nombre atteint");
        Check.True(VultureRules.HasWon(eaten: 5, needed: 4, vultureIsAlive: true), "Nombre dépassé");
        Check.True(!VultureRules.HasWon(eaten: 4, needed: 4, vultureIsAlive: false), "Vautour mort : pas de victoire");
    }

    private static void ArrowsAndWin()
    {
        Check.True(VultureRules.ShowsArrows(option: true, localIsVulture: true, localIsAlive: true, inMeeting: false), "Cas normal");
        Check.True(!VultureRules.ShowsArrows(option: false, localIsVulture: true, localIsAlive: true, inMeeting: false), "Réglage coupé");
        Check.True(!VultureRules.ShowsArrows(option: true, localIsVulture: false, localIsAlive: true, inMeeting: false), "Pas le Vautour");
        Check.True(!VultureRules.ShowsArrows(option: true, localIsVulture: true, localIsAlive: false, inMeeting: false), "Vautour mort");
        Check.True(!VultureRules.ShowsArrows(option: true, localIsVulture: true, localIsAlive: true, inMeeting: true), "En réunion");
        Check.True(VultureRules.IsValidWin(winnerCount: 1, winnerIsVulture: true), "Le Vautour seul");
        Check.True(!VultureRules.IsValidWin(winnerCount: 2, winnerIsVulture: true), "Deux gagnants");
        Check.True(!VultureRules.IsValidWin(winnerCount: 1, winnerIsVulture: false), "Un autre joueur");
    }
}
