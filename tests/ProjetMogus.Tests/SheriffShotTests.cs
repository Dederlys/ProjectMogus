using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Sheriff;

namespace ProjetMogus.Tests;

/// <summary>Tir du Shérif : qui meurt, selon le camp de la cible et l'option des neutres.</summary>
public static class SheriffShotTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Shérif : un imposteur meurt, quelle que soit l'option des neutres", ImpostorDies));
        tests.Add(("Shérif : tirer sur un équipier tue le Shérif, la cible survit", CrewmateShotKillsSheriff));
        tests.Add(("Shérif : un neutre ne meurt que si l'option le permet", NeutralFollowsOption));
        tests.Add(("Shérif : l'explication du journal correspond au résultat", ExplanationMatchesResult));
    }

    private static void ImpostorDies()
    {
        Check.Equal(SheriffShotResult.TargetDies, SheriffShot.Resolve(ShotTargetTeam.Impostor, canKillNeutrals: false), "Imposteur, neutres épargnés");
        Check.Equal(SheriffShotResult.TargetDies, SheriffShot.Resolve(ShotTargetTeam.Impostor, canKillNeutrals: true), "Imposteur, neutres visés");
    }

    private static void CrewmateShotKillsSheriff()
    {
        Check.Equal(SheriffShotResult.SheriffDies, SheriffShot.Resolve(ShotTargetTeam.Crewmate, canKillNeutrals: false), "Équipier, neutres épargnés");
        Check.Equal(SheriffShotResult.SheriffDies, SheriffShot.Resolve(ShotTargetTeam.Crewmate, canKillNeutrals: true), "Équipier, neutres visés");
    }

    private static void NeutralFollowsOption()
    {
        Check.Equal(SheriffShotResult.SheriffDies, SheriffShot.Resolve(ShotTargetTeam.Neutral, canKillNeutrals: false), "Neutre, option coupée");
        Check.Equal(SheriffShotResult.TargetDies, SheriffShot.Resolve(ShotTargetTeam.Neutral, canKillNeutrals: true), "Neutre, option active");
    }

    private static void ExplanationMatchesResult()
    {
        foreach (var team in new[] { ShotTargetTeam.Crewmate, ShotTargetTeam.Impostor, ShotTargetTeam.Neutral })
        {
            foreach (var canKillNeutrals in new[] { false, true })
            {
                var result = SheriffShot.Resolve(team, canKillNeutrals);
                var text = SheriffShot.Explain(team, canKillNeutrals);
                var saysSheriffDies = text.Contains("le Shérif meurt");
                Check.Equal(result == SheriffShotResult.SheriffDies, saysSheriffDies, $"Explication pour {team}, neutres {canKillNeutrals} (« {text} »)");
            }
        }
    }
}
