using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Trapper;

namespace ProjetMogus.Tests;

/// <summary>Trappeur : réserve de pièges, armement, déclenchement, révélation, ce que chacun voit.</summary>
public static class TrapperRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Trappeur : pose un piège s'il en a un, hors évent ; un de plus par tranche de tâches, jusqu'au maximum", Charges));
        tests.Add(("Trappeur : piège armé après le délai, et de nouveau après chaque réunion", IsArmed));
        tests.Add(("Trappeur : le piège note un vivant dans son rayon, une fois, jamais le Trappeur", Catches));
        tests.Add(("Trappeur : piège plein au nombre de joueurs réglé ; vu du Trappeur, des fantômes et des joueurs pris, jamais des autres", Reveal));
        tests.Add(("Trappeur : imposteurs et neutres sont « mauvais » ; retenue selon le réglage", EvilAndHold));
    }

    private static void Charges()
    {
        Check.True(TrapperRules.CanPlace(charges: 1, canMove: true, inVent: false), "Un piège en réserve");
        Check.True(!TrapperRules.CanPlace(charges: 0, canMove: true, inVent: false), "Réserve vide");
        Check.True(!TrapperRules.CanPlace(1, canMove: false, false), "Ne peut pas bouger");
        Check.True(!TrapperRules.CanPlace(1, true, inVent: true), "Dans un évent");

        Check.Equal(1, TrapperRules.ChargesAfterTask(charges: 1, max: 5, tasksDone: 1, tasksPerCharge: 2), "Une tâche sur deux : rien");
        Check.Equal(2, TrapperRules.ChargesAfterTask(1, 5, tasksDone: 2, 2), "Deux tâches : un piège de plus");
        Check.Equal(1, TrapperRules.ChargesAfterTask(1, 5, tasksDone: 3, 2), "Trois tâches : rien");
        Check.Equal(3, TrapperRules.ChargesAfterTask(2, 5, tasksDone: 4, 2), "Quatre tâches : encore un");
        Check.Equal(5, TrapperRules.ChargesAfterTask(charges: 5, max: 5, tasksDone: 6, 2), "Réserve pleine : le piège gagné est perdu");
        Check.Equal(1, TrapperRules.ChargesAfterTask(1, 5, tasksDone: 0, 2), "Aucune tâche : rien");
    }

    private static void IsArmed()
    {
        Check.True(!TrapperRules.IsArmed(secondsSincePlaced: 4f, secondsSinceMeetingEnd: 1000f, armDelay: 5f), "Posé depuis 4 s : pas encore armé");
        Check.True(TrapperRules.IsArmed(5f, 1000f, 5f), "Posé depuis 5 s : armé");
        Check.True(!TrapperRules.IsArmed(60f, secondsSinceMeetingEnd: 2f, 5f), "Réunion finie depuis 2 s : désarmé");
        Check.True(TrapperRules.IsArmed(60f, secondsSinceMeetingEnd: 5f, 5f), "Réunion finie depuis 5 s : réarmé");
    }

    private static void Catches()
    {
        Check.True(TrapperRules.Catches(armed: true, revealed: false, playerAlive: true, playerIsTrapper: false, playerInVent: false, alreadyCaught: false, distance: 0.2f), "Cas normal");
        Check.True(!TrapperRules.Catches(true, false, true, false, false, false, distance: 0.5f), "Juste à côté du dessin : pas pris");
        Check.True(TrapperRules.Catches(true, false, true, false, false, false, distance: TrapperRules.Radius), "Juste au bord du rayon");
        Check.True(!TrapperRules.Catches(true, false, true, false, false, false, distance: TrapperRules.Radius + 0.1f), "Hors du rayon");
        Check.True(!TrapperRules.Catches(armed: false, false, true, false, false, false, 0.2f), "Piège pas armé");
        Check.True(!TrapperRules.Catches(true, revealed: true, true, false, false, false, 0.2f), "Piège déjà révélé");
        Check.True(!TrapperRules.Catches(true, false, playerAlive: false, false, false, false, 0.2f), "Fantôme");
        Check.True(!TrapperRules.Catches(true, false, true, playerIsTrapper: true, false, false, 0.2f), "Le Trappeur lui-même");
        Check.True(!TrapperRules.Catches(true, false, true, false, playerInVent: true, false, 0.2f), "Joueur dans un évent");
        Check.True(!TrapperRules.Catches(true, false, true, false, false, alreadyCaught: true, 0.2f), "Déjà noté par ce piège");
    }

    private static void Reveal()
    {
        Check.True(!TrapperRules.IsRevealed(caughtCount: 2, needed: 3), "Deux joueurs sur trois");
        Check.True(TrapperRules.IsRevealed(caughtCount: 3, needed: 3), "Trois joueurs : révélé");

        Check.Equal(0f, TrapperRules.Opacity(viewerIsTrapper: false, viewerIsDead: false, armed: true, viewerWasCaught: false), "Les autres vivants ne le voient jamais, même plein (Better Other Roles)");
        Check.Equal(1f, TrapperRules.Opacity(viewerIsTrapper: true, false, armed: true, viewerWasCaught: false), "Le Trappeur voit son piège armé");
        Check.Equal(0.5f, TrapperRules.Opacity(viewerIsTrapper: true, false, armed: false, viewerWasCaught: false), "À moitié tant qu'il n'est pas armé");
        Check.Equal(1f, TrapperRules.Opacity(false, viewerIsDead: true, armed: true, viewerWasCaught: false), "Un fantôme le voit aussi");
        Check.Equal(1f, TrapperRules.Opacity(viewerIsTrapper: false, viewerIsDead: false, armed: true, viewerWasCaught: true), "Le joueur pris voit le piège");
        Check.Equal(1f, TrapperRules.Opacity(false, false, armed: false, viewerWasCaught: true), "Et il le voit encore après une réunion, piège désarmé");
    }

    private static void EvilAndHold()
    {
        Check.True(TrapperRules.IsEvil(isImpostor: true, isNeutral: false), "Imposteur");
        Check.True(TrapperRules.IsEvil(isImpostor: false, isNeutral: true), "Neutre");
        Check.True(!TrapperRules.IsEvil(isImpostor: false, isNeutral: false), "Équipier");

        Check.True(!TrapperRules.Holds(holdSeconds: 0f), "Retenue à 0 : le piège ne retient pas");
        Check.True(TrapperRules.Holds(holdSeconds: 3f), "Retenue réglée");
        Check.True(TrapperRules.HoldContinues(secondsLeft: 1f, playerAlive: true, inMeeting: false), "Temps restant");
        Check.True(!TrapperRules.HoldContinues(secondsLeft: 0f, true, false), "Temps écoulé");
        Check.True(!TrapperRules.HoldContinues(1f, playerAlive: false, false), "Le joueur meurt");
        Check.True(!TrapperRules.HoldContinues(1f, true, inMeeting: true), "Une réunion commence");
    }
}
