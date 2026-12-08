using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Tracker;

namespace ProjetMogus.Tests;

/// <summary>Traqueur : qui il peut suivre, quand la flèche se met à jour et s'affiche, oubli après réunion.</summary>
public static class TrackerRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Traqueur : suit un autre joueur vivant, un seul à la fois", CanTrack));
        tests.Add(("Traqueur : flèche mise à jour à l'intervalle réglé, et tout de suite au départ", NeedsUpdate));
        tests.Add(("Traqueur : flèche chez le Traqueur vivant, hors réunion, quand il suit quelqu'un", ShowsArrow));
        tests.Add(("Traqueur : joueur suivi oublié après une réunion selon le réglage ; bouton des corps selon le réglage", MeetingAndCorpses));
    }

    private static void CanTrack()
    {
        Check.True(TrackerRules.CanTrack(alreadyTracking: false, targetIsAlive: true, targetIsSelf: false), "Cas normal");
        Check.True(!TrackerRules.CanTrack(alreadyTracking: true, targetIsAlive: true, targetIsSelf: false), "Suit déjà quelqu'un");
        Check.True(!TrackerRules.CanTrack(alreadyTracking: false, targetIsAlive: false, targetIsSelf: false), "Cible morte");
        Check.True(!TrackerRules.CanTrack(alreadyTracking: false, targetIsAlive: true, targetIsSelf: true), "Soi-même");
    }

    private static void NeedsUpdate()
    {
        Check.True(TrackerRules.NeedsUpdate(arrowShown: false, sinceUpdate: 0f, interval: 5f), "Flèche pas encore affichée");
        Check.True(!TrackerRules.NeedsUpdate(arrowShown: true, sinceUpdate: 4.9f, interval: 5f), "Intervalle pas écoulé");
        Check.True(TrackerRules.NeedsUpdate(arrowShown: true, sinceUpdate: 5f, interval: 5f), "Intervalle écoulé");
    }

    private static void ShowsArrow()
    {
        Check.True(TrackerRules.ShowsArrow(localIsTracker: true, localIsAlive: true, inMeeting: false, hasTarget: true), "Cas normal");
        Check.True(!TrackerRules.ShowsArrow(localIsTracker: false, localIsAlive: true, inMeeting: false, hasTarget: true), "Pas le Traqueur");
        Check.True(!TrackerRules.ShowsArrow(localIsTracker: true, localIsAlive: false, inMeeting: false, hasTarget: true), "Traqueur mort");
        Check.True(!TrackerRules.ShowsArrow(localIsTracker: true, localIsAlive: true, inMeeting: true, hasTarget: true), "En réunion");
        Check.True(!TrackerRules.ShowsArrow(localIsTracker: true, localIsAlive: true, inMeeting: false, hasTarget: false), "Personne de suivi");
    }

    private static void MeetingAndCorpses()
    {
        Check.True(TrackerRules.ForgetsAfterMeeting(resetOption: true, hasTarget: true), "Réglage actif");
        Check.True(!TrackerRules.ForgetsAfterMeeting(resetOption: false, hasTarget: true), "Réglage coupé");
        Check.True(!TrackerRules.ForgetsAfterMeeting(resetOption: true, hasTarget: false), "Personne de suivi");
        Check.True(TrackerRules.CanTrackCorpses(option: true, localIsAlive: true), "Corps : réglage actif");
        Check.True(!TrackerRules.CanTrackCorpses(option: false, localIsAlive: true), "Corps : réglage coupé");
        Check.True(!TrackerRules.CanTrackCorpses(option: true, localIsAlive: false), "Corps : Traqueur mort");
    }
}
