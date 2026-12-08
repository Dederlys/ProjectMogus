using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Undertaker;

namespace ProjetMogus.Tests;

/// <summary>Croque-mort : saisie et lâcher, messages acceptés, fin du transport, vitesse, blocages, place du cadavre.</summary>
public static class UndertakerRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Croque-mort : saisit un cadavre à portée sans mur, le lâche hors d'un évent", GrabAndDrop));
        tests.Add(("Croque-mort : messages retenus seulement du Croque-mort vivant, un cadavre à la fois", Messages));
        tests.Add(("Croque-mort : le transport s'arrête à la réunion, à sa mort, à son départ, à son changement de rôle ou si le cadavre disparaît", Continues));
        tests.Add(("Croque-mort : vitesse en pourcentage bornée, meurtre bloqué, évents permis par défaut", SpeedAndBlocks));
        tests.Add(("Croque-mort : dans un évent, le cadavre est caché, sur lui, et réapparaît à la sortie ou à la fin du transport", Vents));
        tests.Add(("Croque-mort : le cadavre suit derrière lui, à l'opposé du dernier pas, ou sur lui derrière un mur", BodyPlace));
    }

    private static void GrabAndDrop()
    {
        Check.True(UndertakerRules.InReach(distance: 1f, radius: 1.5f, wallBetween: false), "Assez près, rien entre eux");
        Check.True(!UndertakerRules.InReach(2f, 1.5f, false), "Trop loin");
        Check.True(!UndertakerRules.InReach(1f, 1.5f, wallBetween: true), "Un mur entre eux");

        Check.True(UndertakerRules.CanGrab(bodyInReach: true, dragging: false, canMove: true, inVent: false), "Saisie possible");
        Check.True(!UndertakerRules.CanGrab(bodyInReach: false, false, true, false), "Aucun cadavre à portée");
        Check.True(!UndertakerRules.CanGrab(true, dragging: true, true, false), "Déjà un cadavre en main");
        Check.True(!UndertakerRules.CanGrab(true, false, canMove: false, false), "Ne peut pas bouger");
        Check.True(!UndertakerRules.CanGrab(true, false, true, inVent: true), "Dans un évent");

        Check.True(UndertakerRules.CanDrop(dragging: true, canMove: true, inVent: false), "Lâcher possible");
        Check.True(!UndertakerRules.CanDrop(dragging: false, true, false), "Rien en main");
        Check.True(!UndertakerRules.CanDrop(true, true, inVent: true), "Pas dans un évent");
        Check.True(!UndertakerRules.CanDrop(true, canMove: false, false), "Ne peut pas bouger");
    }

    private static void Messages()
    {
        Check.True(UndertakerRules.AcceptsDrag(senderIsUndertaker: true, senderAlive: true, inMeeting: false, alreadyDragging: false, bodyFound: true), "Saisie retenue");
        Check.True(!UndertakerRules.AcceptsDrag(senderIsUndertaker: false, true, false, false, true), "Pas le Croque-mort");
        Check.True(!UndertakerRules.AcceptsDrag(true, senderAlive: false, false, false, true), "Croque-mort mort");
        Check.True(!UndertakerRules.AcceptsDrag(true, true, inMeeting: true, false, true), "Réunion en cours");
        Check.True(!UndertakerRules.AcceptsDrag(true, true, false, alreadyDragging: true, true), "Un seul cadavre à la fois");
        Check.True(!UndertakerRules.AcceptsDrag(true, true, false, false, bodyFound: false), "Cadavre introuvable chez ce joueur");

        Check.True(UndertakerRules.AcceptsDrop(senderIsDragger: true), "Lâcher de celui qui traîne");
        Check.True(!UndertakerRules.AcceptsDrop(senderIsDragger: false), "Lâcher d'un autre, ou transport déjà fini ici");
    }

    private static void Continues()
    {
        Check.True(UndertakerRules.DragContinues(draggerIsUndertaker: true, draggerAlive: true, draggerConnected: true, bodyExists: true, inMeeting: false), "Transport en cours");
        Check.True(!UndertakerRules.DragContinues(draggerIsUndertaker: false, true, true, true, false), "Plus Croque-mort (rôle changé)");
        Check.True(!UndertakerRules.DragContinues(true, draggerAlive: false, true, true, false), "Croque-mort mort");
        Check.True(!UndertakerRules.DragContinues(true, true, draggerConnected: false, true, false), "Croque-mort parti");
        Check.True(!UndertakerRules.DragContinues(true, true, true, bodyExists: false, false), "Cadavre mangé par le Vautour");
        Check.True(!UndertakerRules.DragContinues(true, true, true, true, inMeeting: true), "Réunion");
    }

    private static void SpeedAndBlocks()
    {
        Check.Near(1.0, UndertakerRules.SpeedFactor(100f), 0.0001, "100 % : vitesse inchangée");
        Check.Near(0.5, UndertakerRules.SpeedFactor(50f), 0.0001, "50 % : moitié");
        Check.Near(1.5, UndertakerRules.SpeedFactor(150f), 0.0001, "150 %");
        Check.Near(0.5, UndertakerRules.SpeedFactor(0f), 0.0001, "Réglage hors bornes : ramené à 50 %");
        Check.Near(1.5, UndertakerRules.SpeedFactor(400f), 0.0001, "Réglage hors bornes : ramené à 150 %");

        Check.True(UndertakerRules.BlocksKill(dragging: true), "Pas de meurtre en traînant");
        Check.True(!UndertakerRules.BlocksKill(dragging: false), "Meurtre permis sinon");
        Check.True(!UndertakerRules.BlocksVent(dragging: true, ventsAllowedWhileDragging: true), "Réglage par défaut : évents permis en traînant");
        Check.True(UndertakerRules.BlocksVent(dragging: true, ventsAllowedWhileDragging: false), "Réglage coupé : évents interdits en traînant");
        Check.True(!UndertakerRules.BlocksVent(dragging: false, ventsAllowedWhileDragging: false), "Sans cadavre : évents permis");
    }

    private static void Vents()
    {
        Check.True(UndertakerRules.HidesBody(dragging: true, draggerInVent: true), "Dans un évent avec le cadavre : caché");
        Check.True(!UndertakerRules.HidesBody(dragging: true, draggerInVent: false), "Sorti de l'évent : visible");
        Check.True(!UndertakerRules.HidesBody(dragging: false, draggerInVent: true), "Transport fini (réunion, mort, départ) : visible, même s'il est encore dans l'évent");

        Check.Equal(((float X, float Y)?)(5f, 7f), UndertakerRules.BodySpot(5f, 7f, (1f, 0f), inVent: true), "Dans un évent : le cadavre est sur lui, donc à l'évent où il se trouve");
        Check.Equal(((float X, float Y)?)(5f, 7f), UndertakerRules.BodySpot(5f, 7f, null, inVent: true), "Dans un évent, même sans direction : sur lui");

        // Saut d'un évent à l'autre : pas une direction ; à la sortie, le cadavre reste sur lui jusqu'au premier pas.
        Check.Equal(((float X, float Y)?)null, UndertakerRules.StepDirection((1f, 0f), 12f, -3f, inVent: true), "Dans un évent : direction oubliée");
        Check.Equal(((float X, float Y)?)null, UndertakerRules.BodySpot(9f, 9f, UndertakerRules.StepDirection(null, 0f, 0f, inVent: false), inVent: false), "Sortie de l'évent, pas encore de pas : le cadavre ne bouge pas (il est sur lui)");
        Check.Equal(((float X, float Y)?)(0f, 1f), UndertakerRules.StepDirection(null, 0f, 0.2f, inVent: false), "Premier pas après la sortie : nouvelle direction");

        Check.True(!UndertakerRules.CanDrop(dragging: true, canMove: true, inVent: true), "Pas de lâcher dans un évent");
        Check.True(!UndertakerRules.CanGrab(bodyInReach: true, dragging: false, canMove: true, inVent: true), "Pas de saisie depuis un évent");
    }

    private static void BodyPlace()
    {
        Check.Equal(((float X, float Y)?)null, UndertakerRules.NewDirection(null, 0f, 0f), "Pas encore bougé : pas de direction");
        var right = UndertakerRules.NewDirection(null, 0.1f, 0f);
        Check.Equal(((float X, float Y)?)(1f, 0f), right, "Un pas vers la droite");
        Check.Equal(right, UndertakerRules.NewDirection(right, 0.0005f, 0.0005f), "Secousse trop petite : direction gardée");
        var diagonal = UndertakerRules.NewDirection(right, 0.3f, 0.4f)!.Value;
        Check.Near(0.6, diagonal.X, 0.0001, "Direction normalisée (x)");
        Check.Near(0.8, diagonal.Y, 0.0001, "Direction normalisée (y)");

        Check.Equal(((float X, float Y)?)null, UndertakerRules.BodySpot(1f, 1f, null, inVent: false), "Sans direction : le cadavre ne bouge pas");
        var spot = UndertakerRules.BodySpot(1f, 1f, (1f, 0f), inVent: false)!.Value;
        Check.Near(1f - UndertakerRules.BehindDistance, spot.X, 0.0001, "Derrière lui, à l'opposé du pas (x)");
        Check.Near(1f, spot.Y, 0.0001, "Derrière lui (y)");

        Check.Equal((0.6f, 1f), UndertakerRules.Settle((0.6f, 1f), 1f, 1f, wallBetween: false), "Rien entre eux : derrière lui");
        Check.Equal((1f, 1f), UndertakerRules.Settle((0.6f, 1f), 1f, 1f, wallBetween: true), "Un mur : sur lui");
    }
}
