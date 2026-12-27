using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Bait;

namespace ProjetMogus.Tests;

/// <summary>Appât : quel meurtre le déclenche, quel délai, et ce que fait le tueur à la fin.</summary>
public static class BaitRuleTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Appât : déclenché par le meurtre d'un Appât, sauf s'il se tue lui-même", Triggers));
        tests.Add(("Appât : une mort par la bombe du Poseur de bombe ne le déclenche pas", NotByBomb));
        tests.Add(("Appât : délai tiré entre les deux bornes incluses", DelayBetweenBounds));
        tests.Add(("Appât : minimum plus grand que le maximum ramené au maximum", MinAboveMax));
        tests.Add(("Appât : bornes égales ou nulles, pas de tirage", NoDrawWhenBoundsMatch));
        tests.Add(("Appât : à la fin du délai, le tueur vivant signale le corps", DecisionAtTheEnd));
        tests.Add(("Appât : un corps mangé par le Vautour pendant le délai n'est pas signalé", NotWhenBodyEaten));
        tests.Add(("Appât : avec le tirage du mod, les délais varient et couvrent toutes les valeurs entre les bornes", RealDrawVaries));
    }

    // Même tirage que BaitEvents : en jeu, les premiers délais relevés valaient tous 8 s entre 5 et 10 s.
    private static void RealDrawVaries()
    {
        var dice = new Random();
        var seen = new SortedSet<int>();
        for (var draw = 0; draw < 600; draw++) seen.Add(BaitRule.Delay(5, 10, (low, high) => dice.Next(low, high + 1)));

        Check.Equal("5, 6, 7, 8, 9, 10", string.Join(", ", seen), "Valeurs tirées sur 600 essais");
    }

    private static void Triggers()
    {
        Check.True(BaitRule.Triggers(targetIsBait: true, killerIsTarget: false, killedByBomb: false), "Appât tué par un autre joueur");
        Check.True(!BaitRule.Triggers(targetIsBait: false, killerIsTarget: false, killedByBomb: false), "La victime n'est pas un Appât");
        Check.True(!BaitRule.Triggers(targetIsBait: true, killerIsTarget: true, killedByBomb: false), "Shérif Appât mort de son propre tir");
    }

    // Décision de l'utilisateur : le Poseur vivant est l'auteur du meurtre pour le jeu, mais personne ne signale.
    private static void NotByBomb()
    {
        Check.True(!BaitRule.Triggers(targetIsBait: true, killerIsTarget: false, killedByBomb: true), "Appât tué par la bombe d'un Poseur vivant");
        Check.True(!BaitRule.Triggers(targetIsBait: true, killerIsTarget: true, killedByBomb: true), "Appât tué par la bombe d'un Poseur mort avant (son propre « tueur »)");
    }

    private static void DelayBetweenBounds()
    {
        (int Low, int High)? asked = null;
        var delay = BaitRule.Delay(2, 5, (low, high) =>
        {
            asked = (low, high);
            return 4;
        });

        Check.Equal(4, delay, "Délai tiré");
        Check.Equal<(int, int)?>((2, 5), asked, "Bornes données au tirage");
        Check.Equal(5, BaitRule.Delay(2, 5, (_, _) => 99), "Tirage hors bornes ramené au maximum");
        Check.Equal(2, BaitRule.Delay(2, 5, (_, _) => -3), "Tirage hors bornes ramené au minimum");
    }

    private static void MinAboveMax()
    {
        Check.Equal(3, BaitRule.Delay(8, 3, (_, _) => throw new InvalidOperationException("Aucun tirage attendu")), "Minimum 8, maximum 3");
    }

    private static void NoDrawWhenBoundsMatch()
    {
        Func<int, int, int> noDraw = (_, _) => throw new InvalidOperationException("Aucun tirage attendu");
        Check.Equal(0, BaitRule.Delay(0, 0, noDraw), "Réglages par défaut : signalement immédiat");
        Check.Equal(4, BaitRule.Delay(4, 4, noDraw), "Bornes égales");
        Check.Equal(0, BaitRule.Delay(-2, -1, noDraw), "Bornes négatives ramenées à zéro");
    }

    private static void DecisionAtTheEnd()
    {
        Check.Equal(BaitReportDecision.Report, BaitRule.Decide(killerIsAlive: true, meetingStarted: false, gameOver: false, bodyEaten: false), "Cas normal");
        Check.Equal(BaitReportDecision.KillerDead, BaitRule.Decide(killerIsAlive: false, meetingStarted: false, gameOver: false, bodyEaten: false), "Tueur mort entre-temps");
        Check.Equal(BaitReportDecision.MeetingStarted, BaitRule.Decide(killerIsAlive: true, meetingStarted: true, gameOver: false, bodyEaten: false), "Réunion déjà commencée");
        Check.Equal(BaitReportDecision.GameOver, BaitRule.Decide(killerIsAlive: true, meetingStarted: true, gameOver: true, bodyEaten: false), "Partie finie : passe avant tout");
    }

    // Demande de l'utilisateur (27 décembre 2026) : sans corps, le tueur était désigné sans défense possible.
    private static void NotWhenBodyEaten()
    {
        Check.Equal(BaitReportDecision.BodyEaten, BaitRule.Decide(killerIsAlive: true, meetingStarted: false, gameOver: false, bodyEaten: true), "Corps mangé, tueur vivant");
        Check.Equal(BaitReportDecision.BodyEaten, BaitRule.Decide(killerIsAlive: false, meetingStarted: false, gameOver: false, bodyEaten: true), "Corps mangé, tueur mort entre-temps");
        Check.Equal(BaitReportDecision.MeetingStarted, BaitRule.Decide(killerIsAlive: true, meetingStarted: true, gameOver: false, bodyEaten: true), "Réunion déjà commencée : passe avant");
        Check.Equal(BaitReportDecision.GameOver, BaitRule.Decide(killerIsAlive: true, meetingStarted: false, gameOver: true, bodyEaten: true), "Partie finie : passe avant tout");
        Check.True(BaitRule.Explain(BaitReportDecision.BodyEaten).Contains("Vautour"), "Le journal nomme le Vautour");
    }
}
