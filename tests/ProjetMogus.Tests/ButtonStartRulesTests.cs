using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Boutons du mod : premier délai au début de la partie.</summary>
public static class ButtonStartRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Boutons : premier délai posé au début de la partie, pas après une réunion", FirstCooldowns));
    }

    private static void FirstCooldowns()
    {
        Check.True(ButtonStartRules.SetsFirstCooldowns(roundStartedByIntro: true), "Début de partie");
        Check.True(!ButtonStartRules.SetsFirstCooldowns(roundStartedByIntro: false), "Après une réunion : MiraAPI s'en charge");
        Check.Equal(30f, ButtonStartRules.FirstTimer(30f), "Délai entier, ou premier délai du rôle");
        Check.Equal(0f, ButtonStartRules.FirstTimer(0f), "Bouton sans délai : prêt tout de suite");
        Check.Equal(0f, ButtonStartRules.FirstTimer(-1f), "Jamais négatif");
    }
}
