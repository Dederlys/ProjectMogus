using System;
using System.Collections.Generic;
using ProjetMogus.Features.Maps;

namespace ProjetMogus.Tests;

/// <summary>Réglages propres à une carte : quand ils reprennent les réglages de base.</summary>
public static class MapSettingsCopyRuleTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Réglages par carte : repris des réglages de base chaque fois que l'hôte coche la case", EveryTick));
        tests.Add(("Réglages par carte : un preset chargé garde ses propres valeurs", PresetWins));
    }

    private static void EveryTick()
    {
        // Rien ne dépend des fois précédentes : décocher puis recocher copie de nouveau.
        Check.True(MapSettingsCopyRule.ShouldCopy(enabled: true, isHost: true, loadingPreset: false), "Case cochée par l'hôte");
        Check.True(!MapSettingsCopyRule.ShouldCopy(enabled: false, isHost: true, loadingPreset: false), "Case décochée : rien à copier");
        Check.True(!MapSettingsCopyRule.ShouldCopy(enabled: true, isHost: false, loadingPreset: false), "Autre joueur : il reçoit les valeurs de l'hôte");
    }

    private static void PresetWins()
    {
        Check.True(!MapSettingsCopyRule.ShouldCopy(enabled: true, isHost: true, loadingPreset: true), "Preset en cours de lecture");
    }
}
