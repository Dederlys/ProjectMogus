using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Lighter;

namespace ProjetMogus.Tests;

/// <summary>Éclaireur : rayon de vision selon le niveau des lumières, et coupure du Farceur.</summary>
public static class LighterRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Éclaireur : rayon = maximum de la carte x mélange entre « éteintes » et « allumées », sans la vision des équipiers", Radius));
        tests.Add(("Éclaireur : une coupure du Farceur compte comme des lumières éteintes", Blackout));
        tests.Add(("Éclaireur : le postfix ne s'applique qu'à l'Éclaireur vivant", Applies));
    }

    private static bool Near(float expected, float actual) => Math.Abs(expected - actual) < 0.0001f;

    private static void Radius()
    {
        // Réglages par défaut (x1,5 allumées, x0,5 éteintes) sur une carte de rayon maximal 3.
        Check.True(Near(4.5f, LighterRules.Radius(3f, lightsLevel: 1f, lightsOnMultiplier: 1.5f, lightsOffMultiplier: 0.5f)), "Lumières allumées : 1,5 fois le maximum");
        Check.True(Near(1.5f, LighterRules.Radius(3f, 0f, 1.5f, 0.5f)), "Lumières éteintes : moitié du maximum");
        Check.True(Near(3f, LighterRules.Radius(3f, 0.5f, 1.5f, 0.5f)), "À mi-niveau : le maximum de la carte");
        Check.True(Near(3.75f, LighterRules.Radius(3f, 0.75f, 1.5f, 0.5f)), "Aux trois quarts");
        Check.True(Near(4.5f, LighterRules.Radius(3f, 4f, 1.5f, 0.5f)), "Niveau au-delà de 1 : ramené à 1");
        Check.True(Near(1.5f, LighterRules.Radius(3f, -1f, 1.5f, 0.5f)), "Niveau sous 0 : ramené à 0");
        Check.True(Near(6f, LighterRules.Radius(3f, 0f, 1f, 2f)), "Éteintes plus larges qu'allumées : le mélange suit les réglages");
        // Séance du 12 décembre : carte à 5, vision des équipiers x0,50 (un équipier voit à 2,5),
        // Éclaireur réglé à x1,00 et x0,75. Seuls les réglages du rôle comptent : 5 et 3,75.
        Check.True(Near(5f, LighterRules.Radius(5f, 1f, 1f, 0.75f)), "Réglage x1,00 : le maximum de la carte, le double d'un équipier à x0,50");
        Check.True(Near(3.75f, LighterRules.Radius(5f, 0f, 1f, 0.75f)), "Lumières éteintes : x0,75 du maximum");
        // Réglage plus bas que la vision des équipiers : il voit moins loin qu'eux, c'est à l'hôte d'y veiller.
        Check.True(Near(1.25f, LighterRules.Radius(5f, 1f, 0.25f, 0.25f)), "Réglage x0,25 : appliqué tel quel");

        Check.True(Near(1f, LighterRules.LightsLevel(1f, tricksterDarkness: 0f)), "Interrupteur plein");
        Check.True(Near(0.4f, LighterRules.LightsLevel(0.4f, 0f)), "Interrupteur à moitié");
        Check.True(Near(0f, LighterRules.LightsLevel(-3f, 0f)), "Niveau négatif ramené à 0");
        Check.True(Near(1f, LighterRules.LightsLevel(7f, 0f)), "Niveau trop haut ramené à 1");
    }

    private static void Blackout()
    {
        Check.True(Near(0.5f, LighterRules.LightsLevel(1f, tricksterDarkness: 0.5f)), "Coupure à mi-chemin : niveau 0,5");
        Check.True(Near(0f, LighterRules.LightsLevel(1f, tricksterDarkness: 1f)), "Lumières allumées mais coupées par le Farceur : niveau 0");
        Check.True(Near(0f, LighterRules.LightsLevel(0.3f, 1f)), "Déjà à moitié éteintes : niveau 0 aussi");

        var level = LighterRules.LightsLevel(1f, 1f);
        Check.True(Near(1.5f, LighterRules.Radius(3f, level, 1.5f, 0.5f)), "Pendant la coupure il voit comme lumières éteintes, pas au minimum de la carte");
    }

    private static void Applies()
    {
        Check.True(LighterRules.Applies(isLighter: true, isDead: false), "Éclaireur vivant");
        Check.True(!LighterRules.Applies(isLighter: true, isDead: true), "Éclaireur mort : vision de fantôme");
        Check.True(!LighterRules.Applies(isLighter: false, isDead: false), "Un autre joueur");
    }
}
