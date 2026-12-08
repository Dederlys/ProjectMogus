using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Modificateurs : un seul par joueur, Amoureux compris.</summary>
public static class OneModifierRuleTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Modificateurs : un seul par joueur, et aucun autre pour un amoureux", CanReceive));
    }

    private static void CanReceive()
    {
        Check.True(OneModifierRule.CanReceive(hasModifier: false, isLover: false), "Sans modificateur : il peut en recevoir un");
        Check.True(!OneModifierRule.CanReceive(hasModifier: true, isLover: false), "Déjà Caméléon : pas Sanglant en plus");
        Check.True(!OneModifierRule.CanReceive(hasModifier: false, isLover: true), "Amoureux : pas d'autre modificateur");
        Check.True(!OneModifierRule.CanReceive(hasModifier: true, isLover: true), "Les deux : rien de plus");
    }
}
