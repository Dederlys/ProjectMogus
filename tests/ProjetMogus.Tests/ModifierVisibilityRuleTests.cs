using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Bouton « Modificateurs » : son propre modificateur, visible en partie de test seulement.</summary>
public static class ModifierVisibilityRuleTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Bouton « Modificateurs » : son modificateur montré en partie de test seulement", ShowsOwnModifier));
        tests.Add(("Bouton « Modificateurs » : la raison du journal suit la décision", Explain));
    }

    private static void ShowsOwnModifier()
    {
        Check.True(ModifierVisibilityRule.ShowsOwnModifier(localHost: true, hasTestPlayers: true), "Hôte local avec joueurs de test : montré");
        Check.True(!ModifierVisibilityRule.ShowsOwnModifier(localHost: true, hasTestPlayers: false), "Partie locale entre vrais joueurs : caché");
        Check.True(!ModifierVisibilityRule.ShowsOwnModifier(localHost: false, hasTestPlayers: true), "Invité d'une partie de test : caché");
        Check.True(!ModifierVisibilityRule.ShowsOwnModifier(localHost: false, hasTestPlayers: false), "Partie en ligne : caché");
    }

    private static void Explain()
    {
        foreach (var localHost in new[] { false, true })
        {
            foreach (var hasTestPlayers in new[] { false, true })
            {
                var shown = ModifierVisibilityRule.ShowsOwnModifier(localHost, hasTestPlayers);
                var reason = ModifierVisibilityRule.Explain(localHost, hasTestPlayers);
                Check.True(reason.StartsWith(shown ? "montré" : "caché", StringComparison.Ordinal),
                    $"Hôte local {localHost}, joueurs de test {hasTestPlayers} : « {reason} »");
            }
        }
    }
}
