using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Chameleon;

namespace ProjetMogus.Tests;

/// <summary>Caméléon : opacité selon le temps d'immobilité, ce que voit chaque spectateur.</summary>
public static class ChameleonRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Caméléon : visible tant qu'il n'est pas immobile assez longtemps, puis il s'efface jusqu'au minimum", Visibility));
        tests.Add(("Caméléon : lui-même et les fantômes le voient toujours à moitié", ShownTo));
        tests.Add(("Caméléon : suivi seulement vivant, introduction finie, hors réunion, hors évent, hors invisibilité du Ninja", IsTracked));
    }

    private static bool Near(float expected, float actual) => Math.Abs(expected - actual) < 0.0001f;

    private static void Visibility()
    {
        Check.True(Near(1f, ChameleonRules.Visibility(stillSeconds: 0f, holdSeconds: 3f, fadeSeconds: 1f, minimum: 0f)), "Vient de bouger");
        Check.True(Near(1f, ChameleonRules.Visibility(3f, 3f, 1f, 0f)), "Juste à la fin de l'attente : encore visible");
        Check.True(Near(0.5f, ChameleonRules.Visibility(3.5f, 3f, 1f, 0f)), "À la moitié du fondu");
        Check.True(Near(0f, ChameleonRules.Visibility(4f, 3f, 1f, 0f)), "Fondu fini : invisible");
        Check.True(Near(0f, ChameleonRules.Visibility(60f, 3f, 1f, 0f)), "Longtemps après : toujours invisible");
        Check.True(Near(0.65f, ChameleonRules.Visibility(3.5f, 3f, 1f, 0.3f)), "Moitié du fondu vers un minimum de 30 %");
        Check.True(Near(0.3f, ChameleonRules.Visibility(10f, 3f, 1f, 0.3f)), "Minimum réglé à 30 %");
        Check.True(Near(0f, ChameleonRules.Visibility(3.1f, 3f, 0f, 0f)), "Fondu nul : disparaît d'un coup");
    }

    private static void ShownTo()
    {
        Check.True(Near(0f, ChameleonRules.ShownTo(0f, viewerIsSelf: false, viewerIsDead: false)), "Un autre vivant ne le voit plus");
        Check.True(Near(0.5f, ChameleonRules.ShownTo(0f, viewerIsSelf: true, viewerIsDead: false)), "Lui-même se voit à moitié");
        Check.True(Near(0.5f, ChameleonRules.ShownTo(0f, viewerIsSelf: false, viewerIsDead: true)), "Un fantôme le voit à moitié");
        Check.True(Near(0.8f, ChameleonRules.ShownTo(0.8f, viewerIsSelf: true, viewerIsDead: false)), "Au-dessus de la moitié : opacité réelle");
    }

    private static void IsTracked()
    {
        Check.True(ChameleonRules.IsTracked(alive: true, inIntro: false, inMeeting: false, inVent: false, hiddenByOtherEffect: false), "Cas normal");
        Check.True(!ChameleonRules.IsTracked(alive: false, false, false, false, false), "Mort");
        Check.True(!ChameleonRules.IsTracked(true, inIntro: true, false, false, false), "Pendant l'introduction : visible au départ");
        Check.True(!ChameleonRules.IsTracked(true, false, inMeeting: true, false, false), "En réunion");
        Check.True(!ChameleonRules.IsTracked(true, false, false, inVent: true, false), "Dans un évent");
        Check.True(!ChameleonRules.IsTracked(true, false, false, false, hiddenByOtherEffect: true), "Ninja invisible");
    }
}
