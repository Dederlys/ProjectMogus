using System;
using System.Collections.Generic;
using ProjetMogus.Features.Maps;

namespace ProjetMogus.Tests;

/// <summary>Vision par crans de 0,125 : valeurs atteignables et affichage.</summary>
public static class VisionStepsTests
{
    // Bornes de la vision dans le jeu et dans les réglages par carte du mod.
    private const float Min = 0.25f;
    private const float Max = 5f;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Vision : 0,375 se règle, entre 0,25 et 0,5", HalfwayIsReachable));
        tests.Add(("Vision : toute valeur déjà réglée par 0,25 reste sur la grille", OldValuesStayReachable));
        tests.Add(("Vision : les bornes tombent sur un cran", BoundsAreOnGrid));
        tests.Add(("Vision : une valeur hors grille est reconnue", OffGridIsSeen));
        tests.Add(("Vision : troisième décimale seulement quand il en faut une", ThirdDecimalOnlyWhenNeeded));
    }

    private static void HalfwayIsReachable()
    {
        Check.True(VisionSteps.OnGrid(0.375f, Min), "0,375");
        Check.True(Math.Abs((Min + VisionSteps.Step) - 0.375f) < 0.0001f, "Un cran au-dessus de 0,25");
    }

    private static void OldValuesStayReachable()
    {
        for (var value = Min; value <= Max + 0.0001f; value += VisionSteps.GameStep)
        {
            Check.True(VisionSteps.OnGrid(value, Min), $"Valeur {value}");
        }
    }

    private static void BoundsAreOnGrid()
    {
        Check.True(VisionSteps.OnGrid(Min, Min), "Borne basse");
        Check.True(VisionSteps.OnGrid(Max, Min), "Borne haute");
    }

    private static void OffGridIsSeen()
    {
        Check.True(!VisionSteps.OnGrid(0.3f, Min), "0,3");
        Check.True(!VisionSteps.OnGrid(0.125f, Min), "Sous la borne basse");
    }

    private static void ThirdDecimalOnlyWhenNeeded()
    {
        Check.Equal("0.375", VisionSteps.Show(0.375f), "0,375");
        Check.Equal("0.25", VisionSteps.Show(0.25f), "0,25");
        Check.Equal("0.50", VisionSteps.Show(0.5f), "0,5");
        Check.Equal("1.00", VisionSteps.Show(1f), "1");
        Check.Equal("1.625", VisionSteps.Show(1.625f), "1,625");
    }
}
