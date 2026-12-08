using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Deputy;

namespace ProjetMogus.Tests;

/// <summary>Adjoint : menottes posées, acceptées, déclenchées, bloquées, perdues ; promotion en Shérif.</summary>
public static class DeputyRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Adjoint : menottes restantes, qui a le bouton, quand on peut menotter", Placing));
        tests.Add(("Adjoint : message de menottes accepté seulement d'un porteur vivant, vers une cible vivante, hors réunion, avec des menottes restantes", Accepts));
        tests.Add(("Adjoint : un clic de la cible passe, déclenche une menotte en attente, ou est bloqué ; bouton grisé, mort, réunion et sortie d'évent passent", Clicks));
        tests.Add(("Adjoint : réunion (actives arrêtées, en attente gardées), mort de la cible (tout oublié), décompte", MeetingAndDeath));
        tests.Add(("Adjoint : promotion tout de suite ou après la réunion (éjection comprise), jamais pour l'éjecté, boutons affichés à la reprise", Promotion));
    }

    private static void Placing()
    {
        Check.Equal(3, DeputyRules.CuffsLeft(max: 3, used: 0), "Aucune posée");
        Check.Equal(1, DeputyRules.CuffsLeft(3, used: 2), "Deux posées");
        Check.Equal(0, DeputyRules.CuffsLeft(3, used: 5), "Jamais négatif");

        Check.True(DeputyRules.HasCuffs(isDeputy: true, isPromotedSheriff: false, keepsCuffs: false), "L'Adjoint a le bouton");
        Check.True(DeputyRules.HasCuffs(false, isPromotedSheriff: true, keepsCuffs: true), "Le Shérif promu le garde si le réglage le dit");
        Check.True(!DeputyRules.HasCuffs(false, isPromotedSheriff: true, keepsCuffs: false), "Le Shérif promu le perd sinon");
        Check.True(!DeputyRules.HasCuffs(false, false, keepsCuffs: true), "Un Shérif qui n'a jamais été Adjoint n'a pas le bouton");

        Check.True(DeputyRules.CanCuff(cuffsLeft: 1, targetAlive: true, canMove: true), "Cas normal");
        Check.True(!DeputyRules.CanCuff(cuffsLeft: 0, true, true), "Plus de menottes");
        Check.True(!DeputyRules.CanCuff(1, targetAlive: false, true), "Cible morte ou absente");
        Check.True(!DeputyRules.CanCuff(1, true, canMove: false), "Ne peut pas bouger");
    }

    private static void Accepts()
    {
        Check.True(DeputyRules.AcceptsCuff(senderHasCuffs: true, senderAlive: true, targetAlive: true, inMeeting: false, cuffsLeft: 1), "Cas normal");
        Check.True(!DeputyRules.AcceptsCuff(senderHasCuffs: false, true, true, false, 1), "Expéditeur sans bouton Menotter");
        Check.True(!DeputyRules.AcceptsCuff(true, senderAlive: false, true, false, 1), "Expéditeur mort");
        Check.True(!DeputyRules.AcceptsCuff(true, true, targetAlive: false, false, 1), "Cible morte");
        Check.True(!DeputyRules.AcceptsCuff(true, true, true, inMeeting: true, 1), "Réunion en cours");
        Check.True(!DeputyRules.AcceptsCuff(true, true, true, false, cuffsLeft: 0), "Plus de menottes");

        Check.Equal(CuffRefusal.None, DeputyRules.RefusalOf(true, true, true, false, 1), "Raison : aucune");
        Check.Equal(CuffRefusal.NoCuffButton, DeputyRules.RefusalOf(false, false, false, true, 0), "Raison : la première qui manque, le bouton");
        Check.Equal(CuffRefusal.SenderDead, DeputyRules.RefusalOf(true, false, true, false, 1), "Raison : expéditeur mort");
        Check.Equal(CuffRefusal.TargetGone, DeputyRules.RefusalOf(true, true, false, false, 1), "Raison : cible partie");
        Check.Equal(CuffRefusal.Meeting, DeputyRules.RefusalOf(true, true, true, true, 1), "Raison : réunion commencée avant le message");
        Check.Equal(CuffRefusal.NoCuffsLeft, DeputyRules.RefusalOf(true, true, true, false, 0), "Raison : plus de menottes");
    }

    // Clic d'un joueur vivant, hors réunion, sur un bouton utilisable, hors évent.
    private static CuffClick Click(int pending, float active) =>
        DeputyRules.Resolve(buttonUsable: true, alive: true, inMeetingOrExile: false, leavesVent: false, pending, active);

    private static void Clicks()
    {
        Check.Equal(CuffClick.Passes, Click(pending: 0, active: 0f), "Rien du tout : le clic passe");
        Check.Equal(CuffClick.Triggers, Click(pending: 1, active: 0f), "Une menotte en attente : elle se déclenche");
        Check.Equal(CuffClick.Blocked, Click(pending: 0, active: 5f), "Menottes actives : clic bloqué");
        Check.Equal(CuffClick.Blocked, Click(pending: 0, active: 0.01f), "Un reste infime de menottes bloque encore");
        Check.Equal(CuffClick.Blocked, Click(pending: 2, active: 5f), "Actives et en attente : bloqué, sans consommer la suivante");
        Check.Equal(1, DeputyRules.PendingAfterTrigger(2), "Une menotte consommée");
        Check.Equal(0, DeputyRules.PendingAfterTrigger(0), "Jamais négatif");
        Check.Equal(CuffClick.Triggers, Click(DeputyRules.PendingAfterTrigger(2), 0f), "Les menottes se déclenchent l'une après l'autre");

        Check.Equal(CuffClick.Passes, DeputyRules.Resolve(buttonUsable: false, true, false, false, pending: 1, 0f), "Bouton grisé : rien ne se déclenche");
        Check.Equal(CuffClick.Passes, DeputyRules.Resolve(buttonUsable: false, true, false, false, 0, activeSecondsLeft: 5f), "Bouton grisé : rien à bloquer");
        Check.Equal(CuffClick.Passes, DeputyRules.Resolve(true, alive: false, false, false, 1, 5f), "Joueur mort : jamais menotté");
        Check.Equal(CuffClick.Passes, DeputyRules.Resolve(true, true, inMeetingOrExile: true, false, 1, 5f), "Réunion ou éjection : rien n'est contrôlé");
        Check.Equal(CuffClick.Passes, DeputyRules.Resolve(true, true, false, leavesVent: true, pending: 1, 0f), "Sortie d'évent : ne déclenche pas les menottes");
        Check.Equal(CuffClick.Passes, DeputyRules.Resolve(true, true, false, leavesVent: true, 0, activeSecondsLeft: 5f), "Sortie d'évent : jamais bloquée");
        Check.Equal(CuffClick.Blocked, DeputyRules.Resolve(true, true, false, leavesVent: false, 0, activeSecondsLeft: 5f), "Entrée dans un évent : bloquée");
    }

    private static void MeetingAndDeath()
    {
        var meeting = DeputyRules.AfterReset(CuffReset.MeetingStart, pending: 2);
        Check.Equal(2, meeting.Pending, "Réunion : les menottes en attente restent");
        Check.Equal(0f, meeting.ActiveSeconds, "Réunion : les actives s'arrêtent");
        Check.Equal(0, DeputyRules.AfterReset(CuffReset.MeetingStart, pending: -1).Pending, "Réunion : jamais négatif");

        var death = DeputyRules.AfterReset(CuffReset.Death, pending: 2);
        Check.Equal(0, death.Pending, "Mort : en attente oubliées");
        Check.Equal(0f, death.ActiveSeconds, "Mort : actives oubliées");

        Check.Equal(4f, DeputyRules.SecondsAfterTick(5f, 1f), "Une seconde de moins");
        Check.Equal(0f, DeputyRules.SecondsAfterTick(0.5f, 1f), "Jamais négatif");
        Check.Equal(15, DeputyRules.SecondsShown(14.2f), "Arrondi au-dessus");
        Check.Equal(15, DeputyRules.SecondsShown(15f), "Durée ronde : affichée telle quelle");
        Check.Equal(1, DeputyRules.SecondsShown(0.1f), "Au moins 1 tant qu'il reste du temps");
        Check.Equal(0, DeputyRules.SecondsShown(0f), "Zéro à la fin");
    }

    private static void Promotion()
    {
        Check.True(DeputyRules.PromotesNow(DeputyPromotion.Immediately, deputyAlive: true, alreadyPromoted: false, anySheriffAlive: false), "Tout de suite : promu");
        Check.True(!DeputyRules.PromotesNow(DeputyPromotion.Never, true, false, false), "Jamais");
        Check.True(!DeputyRules.PromotesNow(DeputyPromotion.AfterMeeting, true, false, false), "Après la réunion : pas tout de suite");
        Check.True(!DeputyRules.PromotesNow(DeputyPromotion.Immediately, deputyAlive: false, false, false), "Adjoint mort");
        Check.True(!DeputyRules.PromotesNow(DeputyPromotion.Immediately, true, alreadyPromoted: true, false), "Déjà promu");
        Check.True(!DeputyRules.PromotesNow(DeputyPromotion.Immediately, true, false, anySheriffAlive: true), "Un autre Shérif est vivant");

        Check.True(DeputyRules.PromotesAfterMeeting(DeputyPromotion.AfterMeeting, sheriffWasLost: true, deputyAlive: true, alreadyPromoted: false, anySheriffAlive: false), "Après la réunion : promu");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.Immediately, true, true, false, false), "Réglage « tout de suite » : rien à la réunion");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.Never, true, true, false, false), "Jamais");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.AfterMeeting, sheriffWasLost: false, true, false, false), "Aucun Shérif n'a disparu : pas de promotion");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.AfterMeeting, true, deputyAlive: false, false, false), "Adjoint mort");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.AfterMeeting, true, true, alreadyPromoted: true, false), "Déjà promu");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.AfterMeeting, true, true, false, anySheriffAlive: true), "Un autre Shérif est vivant");

        Check.Equal(PromotionCheck.Now, DeputyRules.WhenSheriffLost(DeputyPromotion.Immediately, duringExile: false), "Tout de suite : vérifié à la mort");
        Check.Equal(PromotionCheck.Now, DeputyRules.WhenSheriffLost(DeputyPromotion.Immediately, duringExile: true), "Tout de suite : aussi pendant l'éjection");
        Check.Equal(PromotionCheck.None, DeputyRules.WhenSheriffLost(DeputyPromotion.AfterMeeting, duringExile: false), "Après la réunion : mort en manche, on attend la réunion");
        Check.Equal(PromotionCheck.AsMeetingEnd, DeputyRules.WhenSheriffLost(DeputyPromotion.AfterMeeting, duringExile: true), "Après la réunion : Shérif éjecté, c'est déjà la fin de réunion");
        Check.Equal(PromotionCheck.None, DeputyRules.WhenSheriffLost(DeputyPromotion.Never, duringExile: true), "Jamais");

        Check.True(DeputyRules.CountsAsAlive(isDead: false, disconnected: false, beingExiled: false), "Adjoint vivant");
        Check.True(!DeputyRules.CountsAsAlive(false, false, beingExiled: true), "Adjoint en cours d'éjection : pas promu");
        Check.True(!DeputyRules.CountsAsAlive(isDead: true, false, false), "Adjoint mort");
        Check.True(!DeputyRules.CountsAsAlive(false, disconnected: true, false), "Adjoint parti");
        Check.True(!DeputyRules.PromotesAfterMeeting(DeputyPromotion.AfterMeeting, true, DeputyRules.CountsAsAlive(false, false, beingExiled: true), false, false),
            "Fin de réunion : l'Adjoint éjecté à cette réunion n'est pas promu");

        Check.True(DeputyRules.ShowsHudNow(inMeeting: false, inExile: false), "En manche : boutons affichés tout de suite");
        Check.True(!DeputyRules.ShowsHudNow(inMeeting: true, false), "En réunion : on attend");
        Check.True(!DeputyRules.ShowsHudNow(false, inExile: true), "Pendant l'éjection : on attend");
        Check.True(DeputyRules.ShowsDeferredHud(deferred: true, inMeeting: false, inExile: false, gameHudActive: true), "Reprise : boutons affichés");
        Check.True(!DeputyRules.ShowsDeferredHud(deferred: true, false, false, gameHudActive: false), "Interface du jeu pas encore revenue (choix d'apparition)");
        Check.True(!DeputyRules.ShowsDeferredHud(deferred: true, false, inExile: true, true), "Encore dans l'éjection");
        Check.True(!DeputyRules.ShowsDeferredHud(deferred: false, false, false, true), "Rien en attente");
    }
}
