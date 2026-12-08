using System;
using System.Collections.Generic;
using ProjetMogus.Features.Online;

namespace ProjetMogus.Tests;

/// <summary>Annonce du mod aux serveurs officiels : quand, et avec quel identifiant.</summary>
public static class ModRegistrationRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("En ligne : l'identifiant du mod est un GUID version 4 valide", GuidIsValid));
        tests.Add(("En ligne : l'hôte annonce ProjetMogus, sauf si un autre mod l'a déjà fait", OnlineRegisters));
        tests.Add(("Hors ligne : jamais d'identifiant, même posé par un autre mod", OfflineNeverRegisters));
    }

    private static void GuidIsValid()
    {
        Check.True(Guid.TryParse(ModRegistrationRules.ModGuid, out var guid), "Identifiant lisible comme GUID");
        Check.True(guid != Guid.Empty, "Identifiant non nul");
        Check.Equal('4', ModRegistrationRules.ModGuid[14], "Version du GUID");
    }

    private static void OnlineRegisters()
    {
        Check.Equal(ModRegistrationRules.ModGuid, ModRegistrationRules.Decide(true, null).Guid, "Aucun identifiant (null)");
        Check.Equal(ModRegistrationRules.ModGuid, ModRegistrationRules.Decide(true, "").Guid, "Aucun identifiant (vide)");
        Check.Equal("autre", ModRegistrationRules.Decide(true, "autre").Guid, "Identifiant d'un autre mod gardé");
    }

    private static void OfflineNeverRegisters()
    {
        Check.Equal("", ModRegistrationRules.Decide(false, null).Guid, "Hors ligne, rien de posé");
        Check.Equal("", ModRegistrationRules.Decide(false, "autre").Guid, "Hors ligne, identifiant d'un autre mod");
    }
}
