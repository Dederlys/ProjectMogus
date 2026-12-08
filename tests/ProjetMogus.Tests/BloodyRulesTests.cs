using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Bloody;

namespace ProjetMogus.Tests;

/// <summary>Sanglant : quand la traînée se déclenche, quand une goutte tombe, comment elle s'efface, quand tout s'arrête.</summary>
public static class BloodyRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Sanglant : seul un meurtre réel d'un Sanglant par un autre joueur, hors réunion et hors bombe, déclenche la traînée", Triggers));
        tests.Add(("Sanglant : une goutte toutes les 0,25 s, seulement si le tueur a bougé d'au moins 0,15, jamais dans un évent", Drops));
        tests.Add(("Sanglant : la traînée s'arrête à la fin de sa durée, à la mort du tueur et à la réunion", Ends));
        tests.Add(("Sanglant : une nouvelle traînée remplace l'ancienne (durée et couleur neuves)", Replacement));
        tests.Add(("Sanglant : chaque goutte passe de l'opacité entière à zéro en 10 s, puis disparaît", Fading));
    }

    private static bool Near(float expected, float actual) => Math.Abs(expected - actual) < 0.0001f;

    private static void Triggers()
    {
        Check.True(BloodyRules.Triggers(targetIsBloody: true, targetIsDead: true, killerIsTarget: false, inMeeting: false, killedByBomb: false), "Cas normal");
        Check.True(!BloodyRules.Triggers(targetIsBloody: false, true, false, false, false), "Victime pas Sanglant");
        Check.True(!BloodyRules.Triggers(true, targetIsDead: false, false, false, false), "Cible qui a survécu (bouclier)");
        Check.True(!BloodyRules.Triggers(true, true, killerIsTarget: true, false, false), "Il s'est tué lui-même");
        Check.True(!BloodyRules.Triggers(true, true, false, inMeeting: true, false), "Mort en réunion");
        Check.True(!BloodyRules.Triggers(true, true, false, false, killedByBomb: true), "Tué par la bombe du Poseur de bombe : pas de traînée");
    }

    private static void Drops()
    {
        var trail = new BloodyTrail(colorId: 3, duration: 10f);
        Check.Equal(BloodyStep.Drop, trail.Step(0.02f, 0f, 0f, true, false, false), "Première goutte tout de suite, là où le meurtre a eu lieu");
        Check.Equal(BloodyStep.Nothing, trail.Step(0.1f, 5f, 0f, true, false, false), "Trop tôt : 0,1 s depuis la dernière");
        Check.Equal(BloodyStep.Drop, trail.Step(0.2f, 5f, 0f, true, false, false), "0,3 s écoulées et il a bougé");

        Check.Equal(BloodyStep.Nothing, trail.Step(0.3f, 5.1f, 0f, true, false, false), "Bougé de 0,1 seulement : pas de goutte");
        Check.Equal(BloodyStep.Drop, trail.Step(0.3f, 5.2f, 0f, true, false, false), "Bougé de 0,2 en tout : goutte");
        Check.Equal(BloodyStep.Nothing, trail.Step(0.5f, 6f, 0f, true, false, killerInVent: true), "Dans un évent : aucune goutte");
        Check.Equal(BloodyStep.Drop, trail.Step(0.1f, 9f, 2f, true, false, false), "Sorti de l'évent, loin : goutte");

        var still = new BloodyTrail(1, 10f);
        Check.Equal(BloodyStep.Drop, still.Step(0.02f, 1f, 1f, true, false, false), "Première goutte même immobile");
        Check.Equal(BloodyStep.Nothing, still.Step(1f, 1f, 1f, true, false, false), "Immobile : pas de nouvelle goutte, même longtemps après");

        var vented = new BloodyTrail(1, 10f);
        Check.Equal(BloodyStep.Nothing, vented.Step(0.5f, 0f, 0f, true, false, killerInVent: true), "Tué puis dans un évent aussitôt : rien");
        Check.Equal(BloodyStep.Drop, vented.Step(0.02f, 0f, 0f, true, false, false), "Il sort : la goutte tombe");
    }

    private static void Ends()
    {
        var trail = new BloodyTrail(0, duration: 1f);
        Check.Equal(BloodyStep.Drop, trail.Step(0.5f, 0f, 0f, true, false, false), "En cours");
        Check.True(Near(0.5f, trail.SecondsLeft), "Il reste 0,5 s");
        Check.Equal(BloodyStep.EndedTime, trail.Step(0.5f, 9f, 9f, true, false, false), "Durée écoulée");

        Check.Equal(BloodyStep.EndedKillerDead, new BloodyTrail(0, 10f).Step(0.02f, 0f, 0f, killerAlive: false, inMeeting: false, killerInVent: false), "Tueur mort");
        Check.Equal(BloodyStep.EndedMeeting, new BloodyTrail(0, 10f).Step(0.02f, 0f, 0f, true, inMeeting: true, false), "Réunion");
        Check.Equal(BloodyStep.EndedMeeting, new BloodyTrail(0, 10f).Step(0.02f, 0f, 0f, killerAlive: false, inMeeting: true, killerInVent: false), "Réunion avant la mort du tueur");
    }

    private static void Replacement()
    {
        var old = new BloodyTrail(colorId: 2, duration: 10f);
        old.Step(8f, 0f, 0f, true, false, false);
        Check.True(Near(2f, old.SecondsLeft), "L'ancienne traînée touche à sa fin");

        // Le jeu range la nouvelle à la place de l'ancienne, pour le même tueur.
        var traces = new Dictionary<byte, BloodyTrail> { [5] = old };
        traces[5] = new BloodyTrail(colorId: 7, duration: 10f);
        Check.Equal(7, traces[5].ColorId, "Couleur de la nouvelle victime");
        Check.True(Near(10f, traces[5].SecondsLeft), "Durée repartie en entier");
        Check.Equal(BloodyStep.Drop, traces[5].Step(0.02f, 3f, 3f, true, false, false), "La nouvelle traînée pose sa première goutte tout de suite");
    }

    private static void Fading()
    {
        Check.True(Near(1f, BloodyRules.DropOpacity(0f)), "Goutte neuve : opaque");
        Check.True(Near(0.5f, BloodyRules.DropOpacity(5f)), "À mi-vie : moitié");
        Check.True(Near(0f, BloodyRules.DropOpacity(10f)), "Fin de vie : transparente");
        Check.True(Near(0f, BloodyRules.DropOpacity(30f)), "Jamais en dessous de zéro");
        Check.True(Near(1f, BloodyRules.DropOpacity(-1f)), "Jamais au-dessus de un");
        Check.True(!BloodyRules.DropIsGone(9.9f), "Presque finie : encore là");
        Check.True(BloodyRules.DropIsGone(10f), "Finie : détruite");
    }
}
