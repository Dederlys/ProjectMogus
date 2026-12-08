using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Detective;

namespace ProjetMogus.Tests;

/// <summary>Détective : qui laisse des empreintes, comment elles s'effacent, ce que dit un corps signalé.</summary>
public static class DetectiveRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Détective : empreinte sous chaque joueur vivant, sauf lui-même et dans un évent", LeavesFootprint));
        tests.Add(("Détective : l'empreinte s'efface régulièrement sur sa durée", FootprintAlpha));
        tests.Add(("Détective : nom du tueur, puis type de couleur, puis rien, selon l'ancienneté", ReportOf));
    }

    private static void LeavesFootprint()
    {
        Check.True(DetectiveRules.LeavesFootprint(isAlive: true, isDetective: false, inVent: false), "Joueur vivant");
        Check.True(!DetectiveRules.LeavesFootprint(isAlive: false, isDetective: false, inVent: false), "Mort");
        Check.True(!DetectiveRules.LeavesFootprint(isAlive: true, isDetective: true, inVent: false), "Le Détective lui-même");
        Check.True(!DetectiveRules.LeavesFootprint(isAlive: true, isDetective: false, inVent: true), "Dans un évent");
    }

    private static void FootprintAlpha()
    {
        Check.Near(1, DetectiveRules.FootprintAlpha(age: 0f, duration: 5f), 0.001, "À la pose");
        Check.Near(0.5, DetectiveRules.FootprintAlpha(age: 2.5f, duration: 5f), 0.001, "À mi-durée");
        Check.Near(0, DetectiveRules.FootprintAlpha(age: 5f, duration: 5f), 0.001, "À la fin");
        Check.Near(0, DetectiveRules.FootprintAlpha(age: 9f, duration: 5f), 0.001, "Après la fin");
        Check.Near(0, DetectiveRules.FootprintAlpha(age: 0f, duration: 0f), 0.001, "Durée nulle");
    }

    private static void ReportOf()
    {
        Check.Equal(DetectiveReport.KillerColorType, DetectiveRules.ReportOf(secondsSinceKill: 0f, nameTime: 0f, colorTime: 20f), "Nom jamais donné avec le délai à 0 (défaut)");
        Check.Equal(DetectiveReport.KillerName, DetectiveRules.ReportOf(secondsSinceKill: 4f, nameTime: 5f, colorTime: 20f), "Sous le délai du nom");
        Check.Equal(DetectiveReport.KillerColorType, DetectiveRules.ReportOf(secondsSinceKill: 5f, nameTime: 5f, colorTime: 20f), "Au délai du nom : plus le nom");
        Check.Equal(DetectiveReport.KillerColorType, DetectiveRules.ReportOf(secondsSinceKill: 19.9f, nameTime: 5f, colorTime: 20f), "Sous le délai de la couleur");
        Check.Equal(DetectiveReport.TooOld, DetectiveRules.ReportOf(secondsSinceKill: 20f, nameTime: 5f, colorTime: 20f), "Au délai de la couleur : trop ancien");
    }
}
