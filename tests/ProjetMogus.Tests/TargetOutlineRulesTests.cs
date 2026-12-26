using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Contour de la cible d'un bouton de rôle : pas pour un mort, effacé quand le bouton ne sert plus.</summary>
public static class TargetOutlineRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Contour de cible : dessiné seulement si le bouton le demande et que le joueur est vivant", Shows));
        tests.Add(("Contour de cible : le bouton qui ne sert plus lâche sa cible", ReleasesTarget));
    }

    private static void Shows()
    {
        Check.True(TargetOutlineRules.Shows(wanted: true, localAlive: true), "Shérif vivant, cible à portée");
        Check.True(!TargetOutlineRules.Shows(wanted: true, localAlive: false), "Shérif mort de son tir, pas encore fantôme : pas de contour");
        Check.True(!TargetOutlineRules.Shows(wanted: false, localAlive: true), "Contour à retirer");
        Check.True(!TargetOutlineRules.Shows(wanted: false, localAlive: false), "Contour à retirer, joueur mort");
    }

    private static void ReleasesTarget()
    {
        Check.True(TargetOutlineRules.ReleasesTarget(buttonEnabled: false, hasTarget: true), "Devenu fantôme avec une cible encore visée");
        Check.True(!TargetOutlineRules.ReleasesTarget(buttonEnabled: false, hasTarget: false), "Bouton d'un autre rôle, sans cible : rien à faire");
        Check.True(!TargetOutlineRules.ReleasesTarget(buttonEnabled: true, hasTarget: true), "Bouton en service : il garde sa cible");
        Check.True(!TargetOutlineRules.ReleasesTarget(buttonEnabled: true, hasTarget: false), "Bouton en service, personne à portée");
    }
}
