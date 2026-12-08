using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Jester;

namespace ProjetMogus.Tests;

/// <summary>Bouffon : réunion d'urgence, vision, et annonce de victoire recevable.</summary>
public static class JesterRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Bouffon : seul le Bouffon peut se voir refuser la réunion d'urgence", MeetingLockOnlyForJester));
        tests.Add(("Bouffon : pas de tâches pour lui, mais les réparations de sabotage restent", TasksLockedSabotageAllowed));
        tests.Add(("Bouffon : vision des imposteurs seulement pour lui, et seulement avec le réglage", VisionFollowsOption));
        tests.Add(("Bouffon : victoire recevable pour un seul gagnant qui est le Bouffon", WinNeedsOneJester));
        tests.Add(("Bouffon : il reste « le Bouffon » une fois fantôme, pas dans une nouvelle partie", MembershipSurvivesDeath));
    }

    private static void MembershipSurvivesDeath()
    {
        Check.True(JesterRules.IsOrWasJester(wasBefore: false, newRoleIsJester: true, newRoleIsGhost: false), "Il reçoit le rôle : c'est le Bouffon.");
        Check.True(JesterRules.IsOrWasJester(wasBefore: true, newRoleIsJester: false, newRoleIsGhost: true), "Éliminé, il devient fantôme : il reste le Bouffon.");
        Check.True(!JesterRules.IsOrWasJester(wasBefore: false, newRoleIsJester: false, newRoleIsGhost: true), "Un autre joueur devient fantôme : pas le Bouffon.");
        Check.True(!JesterRules.IsOrWasJester(wasBefore: true, newRoleIsJester: false, newRoleIsGhost: false), "Nouvelle partie, autre rôle : il ne l'est plus.");
        Check.True(!JesterRules.IsOrWasJester(wasBefore: false, newRoleIsJester: false, newRoleIsGhost: false), "Un rôle quelconque : pas le Bouffon.");
    }

    private static void MeetingLockOnlyForJester()
    {
        Check.True(JesterRules.CanCallMeeting(isJester: false, jesterAllowed: false), "Un autre joueur garde le bouton, réglage coupé.");
        Check.True(JesterRules.CanCallMeeting(isJester: false, jesterAllowed: true), "Un autre joueur garde le bouton, réglage actif.");
        Check.True(JesterRules.CanCallMeeting(isJester: true, jesterAllowed: true), "Le Bouffon garde le bouton quand le réglage l'y autorise.");
        Check.True(!JesterRules.CanCallMeeting(isJester: true, jesterAllowed: false), "Le Bouffon perd le bouton quand le réglage est coupé.");
    }

    private static void TasksLockedSabotageAllowed()
    {
        Check.True(!JesterRules.CanUseConsole(isJester: true, consoleAllowsImpostors: false), "Le Bouffon ne peut pas utiliser une console de tâche.");
        Check.True(JesterRules.CanUseConsole(isJester: true, consoleAllowsImpostors: true), "Le Bouffon peut réparer un sabotage.");
        Check.True(JesterRules.CanUseConsole(isJester: false, consoleAllowsImpostors: false), "Un autre joueur garde ses consoles de tâche.");
        Check.True(JesterRules.CanUseConsole(isJester: false, consoleAllowsImpostors: true), "Un autre joueur garde les réparations de sabotage.");
    }

    private static void VisionFollowsOption()
    {
        // Lumières coupées : le jeu donne 0,5 ; un imposteur voit 5 x 1,5 = 7,5.
        Check.Near(7.5, JesterRules.LightRadius(isJester: true, impostorVision: true, gameRadius: 0.5f, mapMaxRadius: 5f, impostorLightMod: 1.5f), 0.001, "Bouffon avec la vision des imposteurs");
        Check.Near(0.5, JesterRules.LightRadius(isJester: true, impostorVision: false, gameRadius: 0.5f, mapMaxRadius: 5f, impostorLightMod: 1.5f), 0.001, "Bouffon sans le réglage");
        Check.Near(0.5, JesterRules.LightRadius(isJester: false, impostorVision: true, gameRadius: 0.5f, mapMaxRadius: 5f, impostorLightMod: 1.5f), 0.001, "Autre joueur, réglage actif");
    }

    private static void WinNeedsOneJester()
    {
        Check.True(JesterRules.IsValidWin(winnerCount: 1, winnerIsOrWasJester: true), "Un gagnant, le Bouffon : recevable.");
        Check.True(!JesterRules.IsValidWin(winnerCount: 1, winnerIsOrWasJester: false), "Un gagnant qui n'est pas le Bouffon : refusé.");
        Check.True(!JesterRules.IsValidWin(winnerCount: 0, winnerIsOrWasJester: false), "Aucun gagnant : refusé.");
        Check.True(!JesterRules.IsValidWin(winnerCount: 2, winnerIsOrWasJester: true), "Deux gagnants : refusé.");
    }
}
