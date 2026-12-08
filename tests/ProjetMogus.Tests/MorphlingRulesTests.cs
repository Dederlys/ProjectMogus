using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Morphling;

namespace ProjetMogus.Tests;

/// <summary>Morphling : échantillon, apparence empruntée, délais du bouton.</summary>
public static class MorphlingRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Morphling : échantillon sur un vivant visible, jamais sur lui-même", CanSample));
        tests.Add(("Morphling : morph seulement avec un échantillon, libre de ses mouvements", CanMorph));
        tests.Add(("Morphling : une seconde après l'échantillon, la durée réglée après le morph", ButtonTimes));
        tests.Add(("Morphling : apparence acceptée seulement du Morphling vivant, hors réunion", AcceptsMorph));
        tests.Add(("Morphling : apparence rendue à la fin de la durée, à sa mort, en réunion", MorphEnds));
    }

    private static void CanSample()
    {
        Check.True(MorphlingRules.CanSample(targetAlive: true, targetIsSelf: false, targetInVent: false), "Joueur vivant");
        Check.True(!MorphlingRules.CanSample(targetAlive: false, targetIsSelf: false, targetInVent: false), "Mort");
        Check.True(!MorphlingRules.CanSample(targetAlive: true, targetIsSelf: true, targetInVent: false), "Lui-même");
        Check.True(!MorphlingRules.CanSample(targetAlive: true, targetIsSelf: false, targetInVent: true), "Dans un évent");
    }

    private static void CanMorph()
    {
        Check.True(MorphlingRules.CanMorph(hasSample: true, canMove: true), "Échantillon en poche");
        Check.True(!MorphlingRules.CanMorph(hasSample: false, canMove: true), "Sans échantillon");
        Check.True(!MorphlingRules.CanMorph(hasSample: true, canMove: false), "Bloqué (tâche, évent)");
        Check.True(MorphlingRules.KeepsSample(meetingHappened: false), "Échantillon gardé sans réunion");
        Check.True(!MorphlingRules.KeepsSample(meetingHappened: true), "Échantillon perdu à la réunion");
    }

    private static void ButtonTimes()
    {
        Check.Near(1, MorphlingRules.EffectSeconds(clickWasSample: true, morphDuration: 10f), 0.001, "Après l'échantillon");
        Check.Near(10, MorphlingRules.EffectSeconds(clickWasSample: false, morphDuration: 10f), 0.001, "Après le morph");
        Check.Near(0.1, MorphlingRules.CooldownAfterEffect(hasSample: true, cooldown: 30f), 0.001, "Échantillon en attente : presque pas de délai");
        Check.Near(30, MorphlingRules.CooldownAfterEffect(hasSample: false, cooldown: 30f), 0.001, "Apparence rendue : délai entier");
    }

    private static void AcceptsMorph()
    {
        Check.True(MorphlingRules.AcceptsMorph(senderIsMorphling: true, senderAlive: true, targetKnown: true, inMeeting: false), "Cas normal");
        Check.True(!MorphlingRules.AcceptsMorph(senderIsMorphling: false, true, true, false), "Pas le Morphling");
        Check.True(!MorphlingRules.AcceptsMorph(true, senderAlive: false, true, false), "Morphling mort");
        Check.True(!MorphlingRules.AcceptsMorph(true, true, targetKnown: false, false), "Cible inconnue");
        Check.True(!MorphlingRules.AcceptsMorph(true, true, true, inMeeting: true), "En réunion");
    }

    private static void MorphEnds()
    {
        Check.True(!MorphlingRules.MorphEnds(secondsLeft: 4f, morphlingAlive: true, inMeeting: false), "En cours");
        Check.True(MorphlingRules.MorphEnds(secondsLeft: 0f, morphlingAlive: true, inMeeting: false), "Durée écoulée");
        Check.True(MorphlingRules.MorphEnds(secondsLeft: 4f, morphlingAlive: false, inMeeting: false), "Morphling mort");
        Check.True(MorphlingRules.MorphEnds(secondsLeft: 4f, morphlingAlive: true, inMeeting: true), "Réunion");
    }
}
