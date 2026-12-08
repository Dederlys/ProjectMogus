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
        tests.Add(("Neutre mort : consoles de tâche fermées, réparation des sabotages gardée", CanUseConsole));
        tests.Add(("Neutre mort : retiré des gagnants, sauf fin de partie d'un rôle du mod", KeepsWin));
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
        Check.True(NeutralGhostRules.CanUseConsole(isDeadNeutral: true, consoleAllowsImpostors: true), "Neutre mort, réparation de sabotage");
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
