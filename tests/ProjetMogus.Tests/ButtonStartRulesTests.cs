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
        tests.Add(("Boutons : dix secondes après l'intro, quel que soit le délai réglé", CommonStart));
        tests.Add(("Boutons : un premier délai propre est entamé par l'intro, zéro reste zéro", OwnFirstCooldown));
    }

    private static void FirstCooldowns()
    {
        Check.True(ButtonStartRules.SetsFirstCooldowns(roundStartedByIntro: true), "Début de partie");
        Check.True(!ButtonStartRules.SetsFirstCooldowns(roundStartedByIntro: false), "Après une réunion : MiraAPI s'en charge");
    }

    private static void CommonStart()
    {
        // Shérif, Voleur, Morphling… à 30 s ; Vautour à 15 s ; Médecin, Ingénieur, Traqueur sans délai.
        Check.Equal(10f, ButtonStartRules.FirstTimer(hasOwnFirstCooldown: false, 30f), "Délai réglé de 30 s");
        Check.Equal(10f, ButtonStartRules.FirstTimer(hasOwnFirstCooldown: false, 15f), "Délai réglé de 15 s");
        Check.Equal(10f, ButtonStartRules.FirstTimer(hasOwnFirstCooldown: false, 0f), "Bouton sans délai");
        Check.True(Math.Abs(ButtonStartRules.OriginalStartSeconds - ButtonStartRules.IntroSeconds - ButtonStartRules.AfterIntroSeconds) < 0.0001f, "16,2 s moins l'intro");
    }

    private static void OwnFirstCooldown()
    {
        // Ninja : premier délai de 30 s ; Pyromane : 12,5 s ; l'intro en a déjà pris 6,2.
        Check.True(Math.Abs(ButtonStartRules.FirstTimer(hasOwnFirstCooldown: true, 30f) - 23.8f) < 0.0001f, "Ninja");
        Check.True(Math.Abs(ButtonStartRules.FirstTimer(hasOwnFirstCooldown: true, 12.5f) - 6.3f) < 0.0001f, "Pyromane");
        Check.Equal(0f, ButtonStartRules.FirstTimer(hasOwnFirstCooldown: true, 2.5f), "Premier délai plus court que l'intro");
        Check.Equal(0f, ButtonStartRules.FirstTimer(hasOwnFirstCooldown: true, 0f), "Outil ou « Désamorcer » : prêt tout de suite");
    }
}
