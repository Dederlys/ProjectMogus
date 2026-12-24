using System;
using System.Collections.Generic;
using ProjetMogus.Features.Surprise;

namespace ProjetMogus.Tests;

/// <summary>Réglage « Surprise » : tous imposteurs, chacun contre tous, dernier survivant.</summary>
public static class SurpriseRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Surprise : le mode ne joue qu'en partie classique, réglage coché, hors Entraînement", OnlyInClassicGames));
        tests.Add(("Surprise : tout autre joueur vivant est une cible, imposteur ou non", EveryLivingPlayerIsATarget));
        tests.Add(("Surprise : chacun ne voit que lui-même en imposteur", OnlySelfShownAsImpostor));
        tests.Add(("Surprise : la partie continue à deux vivants, s'arrête à un ou zéro", EndsAtLastSurvivor));
        tests.Add(("Surprise : les fins de partie du jeu sont retenues, pas celle du mode ni le bouton « Fin »", OnlyOwnEndPasses));
        tests.Add(("Surprise : annonce recevable pour un gagnant vivant, ou aucun gagnant", WinNeedsOneLivingWinnerOrNone));
    }

    private static void OnlyInClassicGames()
    {
        Check.True(SurpriseRules.IsOn(optionChecked: true, classicMode: true, freeplay: false), "Coché, partie classique : le mode joue.");
        Check.True(!SurpriseRules.IsOn(optionChecked: false, classicMode: true, freeplay: false), "Décoché : rien ne change.");
        Check.True(!SurpriseRules.IsOn(optionChecked: true, classicMode: false, freeplay: false), "Cache-cache ou mode d'un autre mod : rien ne change.");
        Check.True(!SurpriseRules.IsOn(optionChecked: true, classicMode: true, freeplay: true), "Entraînement : rien ne change.");
    }

    private static void EveryLivingPlayerIsATarget()
    {
        Check.True(SurpriseRules.CanTarget(targetIsSelf: false, targetIsAlive: true, targetIsConnected: true, targetInVent: false, targetOnPlatform: false), "Un autre joueur vivant : cible.");
        Check.True(!SurpriseRules.CanTarget(targetIsSelf: true, targetIsAlive: true, targetIsConnected: true, targetInVent: false, targetOnPlatform: false), "Soi-même : jamais.");
        Check.True(!SurpriseRules.CanTarget(targetIsSelf: false, targetIsAlive: false, targetIsConnected: true, targetInVent: false, targetOnPlatform: false), "Un mort : non.");
        Check.True(!SurpriseRules.CanTarget(targetIsSelf: false, targetIsAlive: true, targetIsConnected: false, targetInVent: false, targetOnPlatform: false), "Un joueur parti : non.");
        Check.True(!SurpriseRules.CanTarget(targetIsSelf: false, targetIsAlive: true, targetIsConnected: true, targetInVent: true, targetOnPlatform: false), "Dans un évent : non, comme dans le jeu.");
        Check.True(!SurpriseRules.CanTarget(targetIsSelf: false, targetIsAlive: true, targetIsConnected: true, targetInVent: false, targetOnPlatform: true), "Sur une plateforme en mouvement : non, comme dans le jeu.");
    }

    private static void OnlySelfShownAsImpostor()
    {
        Check.True(SurpriseRules.ShownAsImpostor(isViewer: true), "Son propre pseudo reste rouge.");
        Check.True(!SurpriseRules.ShownAsImpostor(isViewer: false), "Les autres ne sont pas montrés comme imposteurs.");
    }

    private static void EndsAtLastSurvivor()
    {
        Check.Equal(SurpriseOutcome.Continues, SurpriseRules.Outcome(10), "Dix vivants : la partie continue.");
        Check.Equal(SurpriseOutcome.Continues, SurpriseRules.Outcome(2), "Deux vivants : la partie continue.");
        Check.Equal(SurpriseOutcome.LastSurvivor, SurpriseRules.Outcome(1), "Un vivant : il gagne.");
        Check.Equal(SurpriseOutcome.NobodyLeft, SurpriseRules.Outcome(0), "Aucun vivant : personne ne gagne.");
    }

    private static void OnlyOwnEndPasses()
    {
        Check.True(!SurpriseRules.LetsGameEnd(isSurpriseEnd: false, askedByHostTool: false), "Victoire des imposteurs du jeu : retenue.");
        Check.True(SurpriseRules.LetsGameEnd(isSurpriseEnd: true, askedByHostTool: false), "Fin du mode : elle passe.");
        Check.True(SurpriseRules.LetsGameEnd(isSurpriseEnd: false, askedByHostTool: true), "Bouton « Fin » de l'hôte en partie de test : il passe.");
    }

    private static void WinNeedsOneLivingWinnerOrNone()
    {
        Check.True(SurpriseRules.IsValidWin(winnerCount: 1, winnerIsAlive: true), "Un gagnant vivant : recevable.");
        Check.True(!SurpriseRules.IsValidWin(winnerCount: 1, winnerIsAlive: false), "Un gagnant mort : refusé.");
        Check.True(SurpriseRules.IsValidWin(winnerCount: 0, winnerIsAlive: false), "Aucun gagnant (plus personne en vie) : recevable.");
        Check.True(!SurpriseRules.IsValidWin(winnerCount: 2, winnerIsAlive: true), "Deux gagnants : refusé.");
    }
}
