using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;
using ProjetMogus.Features.Roles.Ninja;

namespace ProjetMogus.Tests;

/// <summary>Marques au sol (sang, trace du Ninja) : derrière les joueurs, mais de très peu.</summary>
public static class GroundMarkRulesTests
{
    // Marge des empreintes du Détective, qui sert de repère (DetectiveState).
    private const float FootprintMargin = 0.001f;

    // Marge d'avant le 22 décembre 2026 : à cette profondeur, la rampe de la Navette de Polus cachait le sang.
    private const float HiddenByRampMargin = 0.01f;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Marques au sol : une marque est derrière un joueur placé à la même hauteur", BehindPlayer));
        tests.Add(("Marques au sol : pas plus loin que les empreintes, dix fois plus près qu'avant", CloseToPlayers));
        tests.Add(("Marques au sol : plus bas sur la carte, plus près de l'écran, comme les joueurs", FollowsHeight));
        tests.Add(("Marques au sol : aucune feuille du tas du Ninja ne passe devant un joueur", HeapStaysBehind));
    }

    private static float PlayerDepth(float y) => y / 1000f;

    private static void BehindPlayer()
    {
        foreach (var y in new[] { -25f, -4.5f, 0f, 12f })
        {
            Check.True(GroundMarkRules.Depth(y) > PlayerDepth(y), $"Marque derrière le joueur à la hauteur {y}");
        }
    }

    private static void CloseToPlayers()
    {
        foreach (var y in new[] { -25f, -4.5f, 0f, 12f })
        {
            var margin = GroundMarkRules.Depth(y) - PlayerDepth(y);
            Check.True(margin <= FootprintMargin + 0.00001f, $"Marge à la hauteur {y} : {margin}");
            Check.True(margin <= (HiddenByRampMargin / 10f) + 0.00001f, $"Dix fois plus près qu'avant à la hauteur {y}");
        }
    }

    private static void FollowsHeight()
    {
        Check.True(GroundMarkRules.Depth(-5f) < GroundMarkRules.Depth(-4f), "Une marque plus basse est plus près de l'écran");
    }

    private static void HeapStaysBehind()
    {
        const float y = -4.5f;
        var bottom = GroundMarkRules.Depth(y, LeafHeapRules.Thickness);
        foreach (var kind in new[] { LeafHeapKind.Ring, LeafHeapKind.BlownRing })
        {
            var count = LeafHeapRules.Layout(kind, 1).Count;
            // La dernière feuille est la plus proche de l'écran (LeafHeap).
            var nearest = bottom - ((count - 1) * LeafHeapRules.DepthStep);
            Check.True(nearest >= GroundMarkRules.Depth(y) - 0.000001f, $"Feuille la plus proche, disposition {kind} : {nearest}");
            Check.True(nearest > PlayerDepth(y), $"Feuille la plus proche derrière le joueur, disposition {kind}");
        }

        Check.True(LeafHeapRules.Thickness < 0.002f, "Le tas reste mince : fond à moins de 0,003 derrière les joueurs");
    }
}
