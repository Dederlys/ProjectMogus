using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Bomber;

namespace ProjetMogus.Tests;

/// <summary>Poseur de bombe : pose, visibilité, clignotement, explosion, qui est touché, auteur du meurtre, désamorçage, réunion.</summary>
public static class BomberRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Poseur de bombe : une bombe à la fois ; message retenu du Poseur vivant hors réunion", Place));
        tests.Add(("Poseur de bombe : vue de lui seul à moitié d'abord, de tous ensuite ; clignote de plus en plus vite", Visibility));
        tests.Add(("Poseur de bombe : explosion à la fin du temps ; touchés : vivants dans le rayon, hors évent, sans bouclier", Hits));
        tests.Add(("Poseur de bombe : le Poseur est l'auteur s'il est vivant ou tué par la même bombe ; sinon la victime", Killer));
        tests.Add(("Poseur de bombe : désamorçage près d'une bombe visible, annulé si on s'éloigne, meurt, ou à la réunion", Defuse));
        tests.Add(("Poseur de bombe : une réunion retire la bombe ; image de l'explosion qui grandit et s'efface", MeetingAndExplosion));
        tests.Add(("Poseur de bombe : le bouton montre la mèche qui reste, arrondie vers le haut, jamais « 0 » avant l'explosion", FuseOnButton));
    }

    private static void Place()
    {
        Check.True(BomberRules.CanPlace(bombInPlace: false, canMove: true, inVent: false), "Pose possible");
        Check.True(!BomberRules.CanPlace(bombInPlace: true, true, false), "Une bombe déjà en place");
        Check.True(!BomberRules.CanPlace(false, canMove: false, false), "Ne peut pas bouger");
        Check.True(!BomberRules.CanPlace(false, true, inVent: true), "Dans un évent");

        Check.True(BomberRules.AcceptsPlace(senderIsBomber: true, senderAlive: true, inMeeting: false), "Bombe retenue");
        Check.True(!BomberRules.AcceptsPlace(senderIsBomber: false, true, false), "Pas le Poseur");
        Check.True(!BomberRules.AcceptsPlace(true, senderAlive: false, false), "Poseur mort");
        Check.True(!BomberRules.AcceptsPlace(true, true, inMeeting: true), "Réunion en cours");

        Check.True(BomberRules.ExplodesOnReplace(oldBombThere: true), "Ancienne bombe encore là (horloge en retard) : elle explose ici avant d'être remplacée");
        Check.True(!BomberRules.ExplodesOnReplace(oldBombThere: false), "Pas d'ancienne bombe : rien à faire exploser");
    }

    private static void Visibility()
    {
        Check.Equal(BomberRules.OwnerEarlyOpacity, BomberRules.Opacity(viewerIsOwner: true, secondsSincePlaced: 1f, visibleAfter: 3f), "Le Poseur la voit tout de suite, à moitié");
        Check.Equal(0f, BomberRules.Opacity(viewerIsOwner: false, 1f, 3f), "Les autres ne la voient pas encore");
        Check.Equal(1f, BomberRules.Opacity(false, secondsSincePlaced: 3f, visibleAfter: 3f), "Après le délai : pleine pour tous");
        Check.Equal(1f, BomberRules.Opacity(true, 5f, 3f), "Après le délai : pleine pour le Poseur aussi");
        Check.Equal(1f, BomberRules.Opacity(false, 0f, visibleAfter: 0f), "Délai nul : visible tout de suite");
        Check.True(!BomberRules.VisibleFor(false, 1f, 3f), "Invisible pour les autres avant le délai");
        Check.True(BomberRules.VisibleFor(true, 1f, 3f), "Visible pour le Poseur");

        Check.True(BomberRules.BlinkHalfPeriod(15f) > BomberRules.BlinkHalfPeriod(8f), "Plus lent loin de l'explosion");
        Check.True(BomberRules.BlinkHalfPeriod(8f) > BomberRules.BlinkHalfPeriod(3f), "Plus rapide en approchant");
        Check.True(BomberRules.BlinkHalfPeriod(3f) > BomberRules.BlinkHalfPeriod(1f), "Très rapide à la fin");
        Check.True(BomberRules.BlinkOn(12.2f) != BomberRules.BlinkOn(11.7f), "Alterne allumé / éteint");
        Check.Equal(1f, BomberRules.BlinkFactor(12.2f), "Allumée : opacité entière");
        Check.Equal(BomberRules.BlinkOffFactor, BomberRules.BlinkFactor(11.7f), "Éteinte : atténuée, jamais invisible");
    }

    private static void Hits()
    {
        Check.True(!BomberRules.ExplodesNow(secondsSincePlaced: 19.9f, fuseSeconds: 20f), "Pas encore");
        Check.True(BomberRules.ExplodesNow(20f, 20f), "À la fin du temps");

        Check.True(BomberRules.IsHit(alive: true, distance: 1.5f, radius: 2f, inVent: false, shielded: false), "Dans le rayon");
        Check.True(BomberRules.IsHit(true, distance: 2f, radius: 2f, false, false), "Au bord du rayon");
        Check.True(!BomberRules.IsHit(true, distance: 2.1f, 2f, false, false), "Hors du rayon");
        Check.True(!BomberRules.IsHit(alive: false, 0f, 2f, false, false), "Déjà mort");
        Check.True(!BomberRules.IsHit(true, 0f, 2f, inVent: true, false), "Dans un évent");
        Check.True(!BomberRules.IsHit(true, 0f, 2f, false, shielded: true), "Bouclier du Médecin");

        Check.True(BomberRules.SavedByShield(true, 1f, 2f, false, shielded: true), "Sauvé par le bouclier");
        Check.True(!BomberRules.SavedByShield(true, 3f, 2f, false, true), "Hors du rayon : pas besoin du bouclier");
        Check.True(!BomberRules.SavedByShield(true, 1f, 2f, false, shielded: false), "Sans bouclier : touché, pas sauvé");

        Check.Equal(BombHit.DiesWithBody, BomberRules.HitOutcome(bombKnown: true, victimAlive: true, gameOver: false, inMeeting: false), "Touché retenu : mort avec corps");
        Check.Equal(BombHit.Refused, BomberRules.HitOutcome(bombKnown: false, true, false, false), "Bombe inconnue");
        Check.Equal(BombHit.Refused, BomberRules.HitOutcome(true, victimAlive: false, false, false), "Déjà mort : pas deux fois");
        Check.Equal(BombHit.Refused, BomberRules.HitOutcome(true, true, gameOver: true, false), "Partie finie");
        // Le message arrive après le début de la réunion chez certains seulement : il doit tuer chez tous.
        Check.Equal(BombHit.DiesWithoutBody, BomberRules.HitOutcome(true, true, false, inMeeting: true), "Réunion en cours : mort quand même, sans corps");
        Check.Equal(BombHit.Refused, BomberRules.HitOutcome(true, victimAlive: false, false, inMeeting: true), "Réunion, déjà mort : rien");
    }

    private static void FuseOnButton()
    {
        Check.Equal(20f, BomberRules.FuseSecondsLeft(secondsSincePlaced: 0f, fuseSeconds: 20f), "À la pose : toute la mèche");
        Check.Equal(12.5f, BomberRules.FuseSecondsLeft(7.5f, 20f), "En cours : le temps réglé moins le temps écoulé");
        Check.Equal(0f, BomberRules.FuseSecondsLeft(20f, 20f), "À la fin du temps : plus rien");
        Check.Equal(0f, BomberRules.FuseSecondsLeft(21f, 20f), "Horloge en retard d'une image : jamais négatif");

        Check.Equal(20, BomberRules.FuseLabel(20f), "Seconde entière : telle quelle");
        Check.Equal(20, BomberRules.FuseLabel(19.01f), "Arrondi vers le haut");
        Check.Equal(13, BomberRules.FuseLabel(12.5f), "Arrondi vers le haut, pas au plus proche");
        Check.Equal(1, BomberRules.FuseLabel(0.4f), "Dernière seconde : « 1 », la bombe n'a pas encore explosé");
        Check.Equal(0, BomberRules.FuseLabel(0f), "Explosion : « 0 »");
        Check.Equal(0, BomberRules.FuseLabel(-0.2f), "Jamais négatif");

        // Le chiffre ne vaut « 0 » qu'au moment où la bombe explose.
        for (var elapsed = 0f; elapsed < 20f; elapsed += 0.37f)
        {
            Check.True(!BomberRules.ExplodesNow(elapsed, 20f), $"Pas d'explosion à {elapsed}");
            Check.True(BomberRules.FuseLabel(BomberRules.FuseSecondsLeft(elapsed, 20f)) >= 1, $"Au moins « 1 » tant qu'elle n'a pas explosé ({elapsed})");
        }
    }

    private static void Killer()
    {
        Check.True(BomberRules.BomberIsKiller(bomberPresent: true, bomberDead: false, bomberKilledByThisBomb: false), "Poseur vivant : auteur");
        Check.True(BomberRules.BomberIsKiller(true, bomberDead: true, bomberKilledByThisBomb: true), "Poseur tué par sa propre bombe : toujours auteur, quel que soit l'ordre des messages");
        Check.True(!BomberRules.BomberIsKiller(true, bomberDead: true, bomberKilledByThisBomb: false), "Poseur mort avant : la victime est son propre « tueur »");
        Check.True(!BomberRules.BomberIsKiller(bomberPresent: false, false, false), "Poseur parti : la victime est son propre « tueur »");
    }

    private static void Defuse()
    {
        Check.True(BomberRules.CanDefuse(alive: true, bombVisible: true, distance: 0.8f, canMove: true), "Désamorçage possible");
        Check.True(!BomberRules.CanDefuse(alive: false, true, 0.8f, true), "Mort");
        Check.True(!BomberRules.CanDefuse(true, bombVisible: false, 0.8f, true), "Bombe pas encore visible pour lui");
        Check.True(!BomberRules.CanDefuse(true, true, distance: 1.2f, true), "Trop loin");
        Check.True(!BomberRules.CanDefuse(true, true, 0.8f, canMove: false), "Ne peut pas bouger");

        Check.True(BomberRules.ShowsDefuse(alive: true, bombVisible: true, distance: 0.9f, defusing: false), "Bouton montré près de la bombe");
        Check.True(!BomberRules.ShowsDefuse(true, true, distance: 3f, defusing: false), "Bouton caché loin de la bombe");
        Check.True(BomberRules.ShowsDefuse(true, true, distance: 1.2f, defusing: true), "Bouton gardé pendant un désamorçage");
        Check.True(!BomberRules.ShowsDefuse(alive: false, true, 0.5f, true), "Jamais pour un mort");

        Check.True(BomberRules.RevealsDefuseButton(shouldShow: true, shown: false, gameHudVisible: true, inMeeting: false), "Remontré près de la bombe");
        Check.True(!BomberRules.RevealsDefuseButton(true, shown: true, true, false), "Déjà affiché : rien à faire");
        Check.True(!BomberRules.RevealsDefuseButton(shouldShow: false, false, true, false), "Pas utile : reste caché");
        Check.True(!BomberRules.RevealsDefuseButton(true, false, gameHudVisible: false, false), "Interface du jeu cachée (carte, écran) : pas remontré par-dessus");
        Check.True(!BomberRules.RevealsDefuseButton(true, false, true, inMeeting: true), "Réunion ou éjection : pas remontré");

        Check.True(BomberRules.DefuseContinues(sameBombThere: true, alive: true, distance: 1.2f, inMeeting: false), "Désamorçage en cours");
        Check.True(!BomberRules.DefuseContinues(true, true, distance: 1.5f, false), "Il s'est éloigné");
        Check.True(!BomberRules.DefuseContinues(sameBombThere: false, true, 0.5f, false), "Bombe explosée ou retirée");
        Check.True(!BomberRules.DefuseContinues(true, alive: false, 0.5f, false), "Mort");
        Check.True(!BomberRules.DefuseContinues(true, true, 0.5f, inMeeting: true), "Réunion");

        Check.True(BomberRules.AcceptsDefuse(sameBombThere: true, defuserAlive: true, inMeeting: false), "Désamorçage retenu");
        Check.True(!BomberRules.AcceptsDefuse(sameBombThere: false, true, false), "Autre bombe, ou déjà explosée ici");
        Check.True(!BomberRules.AcceptsDefuse(true, defuserAlive: false, false), "Désamorceur mort");
        Check.True(!BomberRules.AcceptsDefuse(true, true, inMeeting: true), "Réunion annoncée : déjà retirée");
    }

    private static void MeetingAndExplosion()
    {
        Check.True(BomberRules.RemovedAtMeeting(bombInPlace: true), "La réunion retire la bombe");
        Check.True(!BomberRules.RemovedAtMeeting(bombInPlace: false), "Rien à retirer");

        var start = BomberRules.ExplosionFrame(0f, radius: 2f)!.Value;
        Check.Near(1.0, start.Diameter, 0.0001, "Au début : le quart du diamètre final");
        Check.Near(1.0, start.Alpha, 0.0001, "Au début : opaque");
        var late = BomberRules.ExplosionFrame(BomberRules.ExplosionSeconds * 0.99f, 2f)!.Value;
        Check.True(late.Diameter > 3.9f && late.Diameter <= 4f, "À la fin : presque le double du rayon");
        Check.True(late.Alpha < 0.05f, "À la fin : presque effacée");
        Check.Equal(((float Diameter, float Alpha)?)null, BomberRules.ExplosionFrame(BomberRules.ExplosionSeconds, 2f), "Finie");
    }
}
