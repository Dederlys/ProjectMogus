using System;
using System.Collections.Generic;
using ProjetMogus.Features.Online;

namespace ProjetMogus.Tests;

/// <summary>Serveur moddé dans la liste des régions : ajouté une seule fois.</summary>
public static class ModdedRegionRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Régions : le serveur moddé est ajouté s'il manque", AddedWhenMissing));
        tests.Add(("Régions : le serveur moddé déjà connu n'est pas ajouté deux fois", NotAddedTwice));
    }

    private static void AddedWhenMissing()
    {
        Check.True(ModdedRegionRules.IsMissing(Array.Empty<string?>()), "Liste vide");
        Check.True(ModdedRegionRules.IsMissing(new string?[] { null, "", "https://matchmaker-eu.among.us" }), "Régions officielles seules");
        Check.True(ModdedRegionRules.IsMissing(new string?[] { "https://au-as.duikbo.at" }), "Autre serveur du même domaine");
    }

    private static void NotAddedTwice()
    {
        Check.True(!ModdedRegionRules.IsMissing(new string?[] { "https://matchmaker.among.us", ModdedRegionRules.Address }), "Même adresse");
        Check.True(!ModdedRegionRules.IsMissing(new string?[] { "au-eu.duikbo.at" }), "Sans https");
        Check.True(!ModdedRegionRules.IsMissing(new string?[] { "HTTPS://AU-EU.duikbo.at:443/" }), "Majuscules, port et barre finale");
    }
}
