using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Neutre mort : ses tâches, ses consoles, sa place parmi les gagnants.</summary>
public static class NeutralGhostRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Neutre mort : ses tâches sortent du décompte quand il devient fantôme", LosesTasks));
        tests.Add(("Neutre mort : consoles de tâche fermées, consoles de sabotage laissées au jeu", CanUseConsole));
        tests.Add(("Neutre mort : retiré des gagnants, sauf fin de partie d'un rôle du mod", KeepsWin));
        tests.Add(("Mort sans camp : l'imposteur volé ne sabote plus une fois mort", CanSabotage));
    }

    private static void CanSabotage()
    {
        var robbed = NeutralGhostRules.HasNoTeam(wasNeutral: false, wasRobbed: true);
        Check.True(!NeutralGhostRules.CanSabotage(isDead: true, hasNoTeam: robbed), "Imposteur volé, mort : plus de sabotage");
        Check.True(NeutralGhostRules.CanSabotage(isDead: true, hasNoTeam: false), "Imposteur mort dans son camp : il garde le sabotage");
        Check.True(NeutralGhostRules.CanSabotage(isDead: false, hasNoTeam: false), "Imposteur vivant : il garde le sabotage");
        Check.True(NeutralGhostRules.CanSabotage(isDead: false, hasNoTeam: true), "Joueur sans camp encore vivant : la règle ne retire rien de son vivant");
    }

    private static void LosesTasks()
    {
        Check.True(NeutralGhostRules.LosesTasks(newRoleIsGhost: true, wasNeutral: true), "Neutre qui devient fantôme");
        Check.True(!NeutralGhostRules.LosesTasks(newRoleIsGhost: true, wasNeutral: false), "Équipier qui devient fantôme : ses tâches comptent toujours");
        Check.True(!NeutralGhostRules.LosesTasks(newRoleIsGhost: false, wasNeutral: true), "Neutre qui reçoit son rôle de vivant : rien à faire ici");
    }

    private static void CanUseConsole()
    {
        Check.True(!NeutralGhostRules.CanUseConsole(isDeadNeutral: true, consoleAllowsImpostors: false), "Neutre mort, console de tâche");
        Check.True(NeutralGhostRules.CanUseConsole(isDeadNeutral: true, consoleAllowsImpostors: true), "Neutre mort, console de sabotage : le mod ne s'en mêle pas (le jeu la refuse à tout fantôme)");
        Check.True(NeutralGhostRules.CanUseConsole(isDeadNeutral: false, consoleAllowsImpostors: false), "Autre joueur, console de tâche");
    }

    private static void KeepsWin()
    {
        Check.True(!NeutralGhostRules.KeepsWin(wasNeutral: true, isDead: true, modGameOver: false), "Neutre mort, l'équipage gagne : il ne gagne pas");
        Check.True(NeutralGhostRules.KeepsWin(wasNeutral: true, isDead: true, modGameOver: true), "Bouffon éliminé qui gagne : la liste de l'hôte fait foi");
        Check.True(NeutralGhostRules.KeepsWin(wasNeutral: true, isDead: false, modGameOver: false), "Neutre vivant : son rôle décide déjà");
        Check.True(NeutralGhostRules.KeepsWin(wasNeutral: false, isDead: true, modGameOver: false), "Équipier mort : il gagne avec l'équipage");
    }
}
