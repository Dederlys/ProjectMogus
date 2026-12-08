using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Swapper;

namespace ProjetMogus.Tests;

/// <summary>Échangeur : échanges disponibles, cases cochées, votes déplacés au décompte.</summary>
public static class SwapperRulesTests
{
    private const byte None = SwapperRules.None;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Échangeur : échanges du départ, plus un par tranche de tâches, moins les dépensés", Charges));
        tests.Add(("Échangeur : ne coche qu'un vivant, avec un échange, avant le dépouillement", CanSelect));
        tests.Add(("Échangeur : un clic coche, un second décoche, pas plus de deux cochés", Toggle));
        tests.Add(("Échangeur : confirme une fois, avec deux joueurs vivants cochés ; confirmation retenue une fois par réunion", Confirm));
        tests.Add(("Échangeur : échange appliqué seulement si lui et les deux joueurs sont vivants", IsValidSwap));
        tests.Add(("Échangeur : un vote contre l'un va à l'autre, le vote blanc ne bouge pas", SwapSuspect));
        tests.Add(("Échangeur : aux résultats, les deux cartes échangent leurs places sans se cacher", Slide));
        tests.Add(("Échangeur : pas de réunion d'urgence sans le réglage, pas de réparation lumières/communications", Limits));
    }

    private static void Slide()
    {
        Check.Near(0f, SwapperRules.SlideProgress(0f), 0.001, "Départ");
        Check.Near(0.5f, SwapperRules.SlideProgress(SwapperRules.SlideSeconds / 2f), 0.001, "Mi-temps : mi-trajet");
        Check.Near(1f, SwapperRules.SlideProgress(SwapperRules.SlideSeconds), 0.001, "Arrivée");
        Check.Near(1f, SwapperRules.SlideProgress(60f), 0.001, "Après : reste arrivée");

        // Deux cartes de la même colonne, le cas où elles se croisent de face.
        var start = SwapperRules.SlidePosition(-3f, 1f, -3f, -1f, 0f);
        Check.Near(-3f, start.X, 0.001, "Départ : à sa place (x)");
        Check.Near(1f, start.Y, 0.001, "Départ : à sa place (y)");
        var end = SwapperRules.SlidePosition(-3f, 1f, -3f, -1f, 1f);
        Check.Near(-3f, end.X, 0.001, "Arrivée : à la place de l'autre (x)");
        Check.Near(-1f, end.Y, 0.001, "Arrivée : à la place de l'autre (y)");

        var down = SwapperRules.SlidePosition(-3f, 1f, -3f, -1f, 0.5f);
        var up = SwapperRules.SlidePosition(-3f, -1f, -3f, 1f, 0.5f);
        Check.Near(0.7f, Math.Abs(down.X - up.X), 0.001, "Croisement : chacune de son côté");

        var still = SwapperRules.SlidePosition(2f, 2f, 2f, 2f, 0.5f);
        Check.Near(2f, still.X, 0.001, "Même place : ne bouge pas");
    }

    private static void Charges()
    {
        Check.Equal(1, SwapperRules.Charges(initial: 1, tasksDone: 0, tasksPerCharge: 2, spent: 0), "Départ");
        Check.Equal(1, SwapperRules.Charges(initial: 1, tasksDone: 1, tasksPerCharge: 2, spent: 0), "Une tâche sur deux : rien de plus");
        Check.Equal(2, SwapperRules.Charges(initial: 1, tasksDone: 2, tasksPerCharge: 2, spent: 0), "Deux tâches : un de plus");
        Check.Equal(3, SwapperRules.Charges(initial: 1, tasksDone: 5, tasksPerCharge: 2, spent: 0), "Cinq tâches : deux de plus, pas de maximum");
        Check.Equal(1, SwapperRules.Charges(initial: 1, tasksDone: 4, tasksPerCharge: 2, spent: 2), "Dépensés retirés");
        Check.Equal(0, SwapperRules.Charges(initial: 0, tasksDone: 1, tasksPerCharge: 2, spent: 0), "Zéro au départ");
        Check.Equal(0, SwapperRules.Charges(initial: 1, tasksDone: 0, tasksPerCharge: 2, spent: 3), "Jamais négatif");
        Check.Equal(1, SwapperRules.Charges(initial: 1, tasksDone: 9, tasksPerCharge: 0, spent: 0), "Tranche nulle : aucune recharge");
    }

    private static void CanSelect()
    {
        Check.True(SwapperRules.CanSelect(swapperAlive: true, charges: 1, votingOpen: true, targetAlive: true, targetIsSelf: false, onlyOthers: false, confirmed: false), "Cas normal");
        Check.True(SwapperRules.CanSelect(true, 1, true, true, targetIsSelf: true, onlyOthers: false, false), "Lui-même, permis par défaut");
        Check.True(!SwapperRules.CanSelect(true, 1, true, true, targetIsSelf: true, onlyOthers: true, false), "Lui-même, interdit par le réglage");
        Check.True(!SwapperRules.CanSelect(swapperAlive: false, 1, true, true, false, false, false), "Échangeur mort");
        Check.True(!SwapperRules.CanSelect(true, charges: 0, true, true, false, false, false), "Plus d'échange");
        Check.True(!SwapperRules.CanSelect(true, 1, votingOpen: false, true, false, false, false), "Votes dépouillés");
        Check.True(!SwapperRules.CanSelect(true, 1, true, targetAlive: false, false, false, false), "Cible morte");
        Check.True(!SwapperRules.CanSelect(true, 1, true, true, false, false, confirmed: true), "Échange déjà confirmé : le choix ne change plus");
    }

    private static void Confirm()
    {
        Check.True(SwapperRules.CanConfirm(swapperAlive: true, charges: 1, votingOpen: true, confirmed: false, 3, 5, firstAlive: true, secondAlive: true), "Deux joueurs cochés : il peut confirmer");
        Check.True(!SwapperRules.CanConfirm(true, 1, true, false, 3, None, true, false), "Un seul joueur coché");
        Check.True(!SwapperRules.CanConfirm(true, 1, true, confirmed: true, 3, 5, true, true), "Déjà confirmé");
        Check.True(!SwapperRules.CanConfirm(true, charges: 0, true, false, 3, 5, true, true), "Plus d'échange");
        Check.True(!SwapperRules.CanConfirm(true, 1, votingOpen: false, false, 3, 5, true, true), "Votes dépouillés");
        Check.True(!SwapperRules.CanConfirm(swapperAlive: false, 1, true, false, 3, 5, true, true), "Échangeur mort");
        Check.True(!SwapperRules.CanConfirm(true, 1, true, false, 3, 5, firstAlive: false, true), "Un joueur coché vient de mourir");

        Check.True(SwapperRules.AcceptsConfirm(isSwapper: true, swapperAlive: true, inMeeting: true, alreadyConfirmed: false, 3, 5), "Confirmation retenue");
        Check.True(!SwapperRules.AcceptsConfirm(isSwapper: false, true, true, false, 3, 5), "Pas l'Échangeur");
        Check.True(!SwapperRules.AcceptsConfirm(true, swapperAlive: false, true, false, 3, 5), "Échangeur mort");
        Check.True(!SwapperRules.AcceptsConfirm(true, true, inMeeting: false, false, 3, 5), "Hors réunion");
        Check.True(!SwapperRules.AcceptsConfirm(true, true, true, alreadyConfirmed: true, 3, 5), "Une seule confirmation par réunion");
        Check.True(!SwapperRules.AcceptsConfirm(true, true, true, false, 3, 3), "Deux fois le même joueur");
    }

    private static void Toggle()
    {
        Check.Equal(((byte)3, None), SwapperRules.Toggle(None, None, 3), "Premier clic");
        Check.Equal(((byte)3, (byte)5), SwapperRules.Toggle(3, None, 5), "Second clic sur un autre");
        Check.Equal((None, None), SwapperRules.Toggle(3, None, 3), "Clic sur le seul coché : décoché");
        Check.Equal(((byte)5, None), SwapperRules.Toggle(3, 5, 3), "Clic sur le premier coché : il reste le second");
        Check.Equal(((byte)3, None), SwapperRules.Toggle(3, 5, 5), "Clic sur le second coché : il reste le premier");
        Check.Equal(((byte)3, (byte)5), SwapperRules.Toggle(3, 5, 7), "Troisième joueur : rien ne change");
        Check.True(SwapperRules.IsComplete(3, 5), "Deux cochés : complet");
        Check.True(!SwapperRules.IsComplete(3, None), "Un seul coché : incomplet");
        Check.True(!SwapperRules.IsComplete(3, 3), "Deux fois le même : incomplet");
    }

    private static void IsValidSwap()
    {
        Check.True(SwapperRules.IsValidSwap(swapperAlive: true, 3, 5, firstAlive: true, secondAlive: true), "Cas normal");
        Check.True(!SwapperRules.IsValidSwap(swapperAlive: false, 3, 5, true, true), "Échangeur mort avant le décompte");
        Check.True(!SwapperRules.IsValidSwap(true, 3, None, true, true), "Un seul joueur coché");
        Check.True(!SwapperRules.IsValidSwap(true, 3, 5, firstAlive: false, true), "Premier joueur mort pendant la réunion");
        Check.True(!SwapperRules.IsValidSwap(true, 3, 5, true, secondAlive: false), "Second joueur mort pendant la réunion");
    }

    private static void SwapSuspect()
    {
        Check.Equal((byte)5, SwapperRules.SwapSuspect(3, 3, 5), "Vote contre le premier");
        Check.Equal((byte)3, SwapperRules.SwapSuspect(5, 3, 5), "Vote contre le second");
        Check.Equal((byte)7, SwapperRules.SwapSuspect(7, 3, 5), "Vote contre un autre");
        Check.Equal((byte)253, SwapperRules.SwapSuspect(253, 3, 5), "Vote blanc");
    }

    private static void Limits()
    {
        Check.True(!SwapperRules.CanCallMeeting(isSwapper: true, optionAllows: false), "Échangeur, réglage coupé");
        Check.True(SwapperRules.CanCallMeeting(isSwapper: true, optionAllows: true), "Échangeur, réglage actif");
        Check.True(SwapperRules.CanCallMeeting(isSwapper: false, optionAllows: false), "Autre joueur");
        Check.True(!SwapperRules.CanRepair(isSwapper: true, isLightsOrComms: true), "Échangeur, lumières ou communications");
        Check.True(SwapperRules.CanRepair(isSwapper: true, isLightsOrComms: false), "Échangeur, autre panne ou tâche");
        Check.True(SwapperRules.CanRepair(isSwapper: false, isLightsOrComms: true), "Autre joueur");
    }
}
