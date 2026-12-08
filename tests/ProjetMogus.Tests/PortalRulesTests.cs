using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.PortalMaker;

namespace ProjetMogus.Tests;

/// <summary>Faiseur de portails : pose de la paire, activation, portail d'arrivée.</summary>
public static class PortalRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Faiseur de portails : pose deux portails, pas plus ; la paire s'active à la fin de la réunion suivante", Placing));
        tests.Add(("Faiseur de portails : avant l'activation, seuls lui et les fantômes voient les portails ; ensuite, tous", Visibility));
        tests.Add(("Faiseur de portails : près d'un portail on va à l'autre, de loin on ne passe pas", Destination));
        tests.Add(("Faiseur de portails : « Utiliser » devient « Entrer » près d'un portail, sauf chez le Faiseur ; délai arrêté en réunion", UseButton));
        tests.Add(("Faiseur de portails : lui choisit son portail, de n'importe où selon le réglage, jamais celui où il est", MakerChoice));
        tests.Add(("Faiseur de portails : bouton au nom de la salle, ou de la plus proche en extérieur ; numéroté si c'est la même", RoomNames));
        tests.Add(("Faiseur de portails : attente avant le passage ; tué en chemin ou réunion, on ne passe pas", Waiting));
        tests.Add(("Faiseur de portails : le vert du scanner passe au violet, le reste garde ses couleurs", Violet));
    }

    private static void Placing()
    {
        Check.True(PortalRules.CanStillPlace(0) && PortalRules.CanStillPlace(1), "Bouton « Portail » affiché tant qu'il en reste un à poser");
        Check.True(!PortalRules.CanStillPlace(2), "Paire posée : bouton « Portail » retiré");
        Check.True(PortalRules.CanPlace(placed: 0, canMove: true, inVent: false), "Premier portail");
        Check.True(PortalRules.CanPlace(placed: 1, canMove: true, inVent: false), "Second portail");
        Check.True(!PortalRules.CanPlace(placed: 2, canMove: true, inVent: false), "Paire déjà posée");
        Check.True(!PortalRules.CanPlace(0, canMove: false, false), "Ne peut pas bouger");
        Check.True(!PortalRules.CanPlace(0, true, inVent: true), "Dans un évent");

        Check.True(PortalRules.AcceptsPlace(senderIsMaker: true, senderAlive: true, placed: 1, inMeeting: false), "Pose retenue");
        Check.True(!PortalRules.AcceptsPlace(senderIsMaker: false, true, 0, false), "Pas le Faiseur");
        Check.True(!PortalRules.AcceptsPlace(true, senderAlive: false, 0, false), "Faiseur mort");
        Check.True(!PortalRules.AcceptsPlace(true, true, placed: 2, false), "Troisième portail refusé");
        Check.True(!PortalRules.AcceptsPlace(true, true, 0, inMeeting: true), "En réunion");

        Check.True(!PortalRules.ActivatesAtMeetingEnd(placed: 1), "Un seul portail : rien ne s'active");
        Check.True(PortalRules.ActivatesAtMeetingEnd(placed: 2), "Paire posée : active à la fin de la réunion");
    }

    private static void Visibility()
    {
        Check.Equal(0f, PortalRules.Opacity(viewerIsMaker: false, viewerIsDead: false, active: false), "Pas encore actifs : invisibles pour les autres vivants");
        Check.Equal(0.5f, PortalRules.Opacity(viewerIsMaker: true, viewerIsDead: false, active: false), "Pas encore actifs : le Faiseur les voit à moitié");
        Check.Equal(0.5f, PortalRules.Opacity(viewerIsMaker: false, viewerIsDead: true, active: false), "Pas encore actifs : un fantôme les voit à moitié");
        foreach (var isMaker in new[] { false, true })
        {
            foreach (var isDead in new[] { false, true })
            {
                Check.Equal(1f, PortalRules.Opacity(isMaker, isDead, active: true), $"Actifs : pleinement visibles pour tous (Faiseur : {isMaker}, mort : {isDead})");
            }
        }
    }

    private static void Destination()
    {
        Check.Equal((int?)1, PortalRules.Destination(active: true, canMove: true, nearPortal: 0), "Près du premier : vers le second");
        Check.Equal((int?)0, PortalRules.Destination(true, true, nearPortal: 1), "Près du second : vers le premier");
        Check.Equal((int?)null, PortalRules.Destination(true, true, nearPortal: null), "Loin des portails : rien");
        Check.Equal((int?)null, PortalRules.Destination(active: false, true, 0), "Portails pas encore actifs");
        Check.Equal((int?)null, PortalRules.Destination(true, canMove: false, 0), "Ne peut pas bouger");
    }

    private static void UseButton()
    {
        Check.True(PortalRules.ShowsOnUse(isLivingMaker: false, waiting: false, destination: 1), "Près d'un portail");
        Check.True(PortalRules.ShowsOnUse(false, waiting: true, destination: null), "Pendant l'attente : le décompte reste affiché");
        Check.True(!PortalRules.ShowsOnUse(false, false, destination: null), "Loin des portails : « Utiliser » normal");
        Check.True(!PortalRules.ShowsOnUse(isLivingMaker: true, false, 1), "Le Faiseur a ses deux boutons");
        Check.True(!PortalRules.ShowsOnUse(isLivingMaker: true, waiting: true, null), "Le Faiseur, pendant l'attente");

        Check.Equal(29f, PortalRules.CooldownAfter(30f, elapsed: 1f, paused: false), "Le délai s'écoule");
        Check.Equal(30f, PortalRules.CooldownAfter(30f, 1f, paused: true), "Arrêté en réunion");
        Check.Equal(0f, PortalRules.CooldownAfter(0.5f, 1f, false), "Jamais sous zéro");
    }

    private static void MakerChoice()
    {
        for (var target = 0; target < PortalRules.PortalCount; target++)
        {
            Check.True(PortalRules.MakerCanReach(target, active: true, canMove: true, nearPortal: null, fromAnywhere: true), $"De loin, vers le portail {target + 1}");
            Check.True(!PortalRules.MakerCanReach(target, true, true, nearPortal: null, fromAnywhere: false), "De loin, réglage coupé : rien");
            Check.True(PortalRules.MakerCanReach(target, true, true, nearPortal: 1 - target, fromAnywhere: false), "Depuis l'autre portail, même réglage coupé");
            Check.True(!PortalRules.MakerCanReach(target, true, true, nearPortal: target, fromAnywhere: true), "Déjà sur ce portail");
            Check.True(!PortalRules.MakerCanReach(target, active: false, true, null, true), "Portails pas encore actifs");
            Check.True(!PortalRules.MakerCanReach(target, true, canMove: false, null, true), "Ne peut pas bouger");
        }
    }

    private static void RoomNames()
    {
        var office = new RoomSpot(1, Contains: true, Distance: 0f, Area: 50f, Vague: false);
        var admin = new RoomSpot(2, Contains: true, Distance: 0f, Area: 10f, Vague: false);
        var lab = new RoomSpot(3, Contains: false, Distance: 4f, Area: 80f, Vague: false);
        var storage = new RoomSpot(4, Contains: false, Distance: 2f, Area: 20f, Vague: false);
        var outside = new RoomSpot(5, Contains: true, Distance: 0f, Area: 900f, Vague: true);

        Check.Equal<(int, bool)?>((1, false), PortalRules.RoomOf(new[] { lab, office, storage }), "Dans une salle : la sienne");
        Check.Equal<(int, bool)?>((2, false), PortalRules.RoomOf(new[] { office, admin }), "Dans deux salles à la fois : la plus petite");
        Check.Equal<(int, bool)?>((4, true), PortalRules.RoomOf(new[] { outside, lab, storage }), "En extérieur : la salle la plus proche");
        Check.Equal<(int, bool)?>((1, false), PortalRules.RoomOf(new[] { outside, office }), "Une vraie salle passe avant « Extérieur »");
        Check.Equal<(int, bool)?>(null, PortalRules.RoomOf(new[] { outside }), "Aucune vraie salle sur la carte");

        Check.Equal("Labo", PortalRules.Label("Labo", "Admin", 0), "Noms différents : tels quels");
        Check.Equal("Labo 1", PortalRules.Label("Labo", "Labo", 0), "Même salle : premier");
        Check.Equal("Labo 2", PortalRules.Label("Labo", "Labo", 1), "Même salle : second");
    }

    private static void Waiting()
    {
        Check.True(PortalRules.TravelsAtOnce(delaySeconds: 0f), "Réglage à 0 : passage au clic");
        Check.True(!PortalRules.TravelsAtOnce(delaySeconds: 2f), "2 s : il faut attendre");

        Check.True(PortalRules.TravelContinues(aliveAtStart: true, aliveNow: true, inMeeting: false), "Vivant, pas de réunion : le passage va au bout");
        Check.True(!PortalRules.TravelContinues(aliveAtStart: true, aliveNow: false, inMeeting: false), "Tué pendant l'attente : il ne passe pas");
        Check.True(!PortalRules.TravelContinues(true, true, inMeeting: true), "Une réunion annule le passage");
        Check.True(PortalRules.TravelContinues(aliveAtStart: false, aliveNow: false, inMeeting: false), "Un fantôme passe");

        Check.True(PortalRules.ScanContinues(secondsLeft: 1f, aliveAtStart: true, aliveNow: true, inMeeting: false), "Animation en cours");
        Check.True(!PortalRules.ScanContinues(secondsLeft: 0f, true, true, false), "Temps écoulé : l'animation s'arrête");
        Check.True(!PortalRules.ScanContinues(1f, true, aliveNow: false, false), "Tué en chemin : l'animation s'arrête");
        Check.True(!PortalRules.ScanContinues(1f, true, true, inMeeting: true), "Réunion : l'animation s'arrête");
    }

    private static void Violet()
    {
        var (r, g, b) = PortalRules.ToViolet(0, 255, 0);
        Check.True(b == 255 && g == 0 && r > 100 && r < 200, $"Vert pur : violet franc (obtenu {r}, {g}, {b})");

        (r, g, b) = PortalRules.ToViolet(120, 230, 140);
        Check.True(b == 230 && g == 120 && r > g && r < b, $"Vert pâle : violet pâle, même éclat et même fond clair (obtenu {r}, {g}, {b})");

        Check.Equal(((byte)128, (byte)128, (byte)128), PortalRules.ToViolet(128, 128, 128), "Gris : inchangé");
        Check.Equal(((byte)255, (byte)255, (byte)255), PortalRules.ToViolet(255, 255, 255), "Blanc : inchangé");
        Check.Equal(((byte)200, (byte)30, (byte)30), PortalRules.ToViolet(200, 30, 30), "Rouge : inchangé");
        Check.Equal(((byte)30, (byte)60, (byte)220), PortalRules.ToViolet(30, 60, 220), "Bleu : inchangé");
        Check.Equal(((byte)100, (byte)104, (byte)102), PortalRules.ToViolet(100, 104, 102), "Gris à peine verdâtre : inchangé");

        // Socle de Polus : le métal bleu-vert reste tel quel, le disque vert change comme les anneaux.
        Check.Equal(((byte)129, (byte)154, (byte)153), PortalRules.ToViolet(129, 154, 153, PortalRules.PadLastGreenHue), "Métal du socle : inchangé");
        Check.True(PortalRules.ToViolet(129, 154, 153) != ((byte)129, (byte)154, (byte)153), "Même couleur dans les anneaux : changée");
        Check.Equal(PortalRules.ToViolet(90, 190, 130), PortalRules.ToViolet(90, 190, 130, PortalRules.PadLastGreenHue), "Vert du disque : violet");
    }
}
