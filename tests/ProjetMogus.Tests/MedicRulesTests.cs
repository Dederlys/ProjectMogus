using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Medic;
using ProjetMogus.Ui;

namespace ProjetMogus.Tests;

/// <summary>Médecin : pose du bouclier, meurtres arrêtés, qui voit le contour et les tentatives, rapport.</summary>
public static class MedicRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Médecin : bouclier posable sur un autre joueur vivant, tant qu'il reste l'usage", CanShield));
        tests.Add(("Médecin : le bouclier protège dès le clic, sauf réglé sur « après une réunion »", ActiveOnClick));
        tests.Add(("Médecin : le bouclier actif arrête le meurtre du protégé, sauf perdu à la mort du Médecin", BlocksMurder));
        tests.Add(("Médecin : contour vu selon le réglage ; Médecin et fantômes le voient toujours", SeesShield));
        tests.Add(("Médecin : contour « visible après une réunion » caché aux autres jusqu'à la réunion", SeesShieldAfterMeeting));
        tests.Add(("Médecin : contour vu du protégé après le délai, du Médecin et des fantômes tout de suite", SeesShieldAfterDelay));
        tests.Add(("Éclair : monte, redescend, et s'éteint toujours, même relancé des dizaines de fois", Flash));
        tests.Add(("Bruitage de refus : joué la première fois, pas relancé pendant une rafale de clics", SoundDue));
        tests.Add(("Médecin : tentative arrêtée signalée au tueur, aux fantômes, et selon les réglages", SeesAttempt));
        tests.Add(("Médecin : rapport en secondes arrondies, jamais négatif", SecondsSinceKill));
        tests.Add(("Médecin : le bouclier est oublié au salon, il ne passe pas à la partie suivante", KeepsShield));
    }

    // Partie du 26 décembre 2026 : bouclier de la partie d'avant posé par le n° 4 sur le n° 0 ;
    // à la partie suivante, ZStorm est le n° 4 et Maot le n° 0.
    private static void KeepsShield()
    {
        Check.True(MedicRules.KeepsShield(gameMapPresent: true), "Pendant la partie : le bouclier reste");
        Check.True(!MedicRules.KeepsShield(gameMapPresent: false), "Au salon : le bouclier est oublié");

        const byte oldMedic = 4;
        const byte newZStorm = 4;
        var sees = MedicRules.SeesShield(
            ShieldVisibility.ShieldedAndMedic, ShieldActivation.Instantly, meetingPassed: true, secondsSincePlaced: 300f, displayDelay: 15f,
            viewerIsMedic: newZStorm == oldMedic, viewerIsShielded: false, viewerIsDead: false);
        Check.True(sees, "Ce que donnerait un bouclier gardé : le joueur qui hérite du numéro du Médecin voit le contour, d'où l'oubli au salon");
    }

    private static void CanShield()
    {
        Check.True(MedicRules.CanShield(usesLeft: 1, targetIsAlive: true, targetIsSelf: false), "Cas normal");
        Check.True(!MedicRules.CanShield(usesLeft: 0, targetIsAlive: true, targetIsSelf: false), "Usage déjà consommé");
        Check.True(!MedicRules.CanShield(usesLeft: 1, targetIsAlive: false, targetIsSelf: false), "Cible morte");
        Check.True(!MedicRules.CanShield(usesLeft: 1, targetIsAlive: true, targetIsSelf: true), "Soi-même");
    }

    private static void ActiveOnClick()
    {
        Check.True(MedicRules.ActiveOnClick(ShieldActivation.Instantly), "Tout de suite");
        Check.True(MedicRules.ActiveOnClick(ShieldActivation.InstantlyVisibleAfterMeeting), "Tout de suite, vu plus tard");
        Check.True(!MedicRules.ActiveOnClick(ShieldActivation.AfterMeeting), "Après une réunion");
    }

    private static void BlocksMurder()
    {
        Check.True(MedicRules.BlocksMurder(targetIsShielded: true, shieldActive: true, medicIsDead: false, lostWhenMedicDies: false), "Protégé, bouclier actif");
        Check.True(!MedicRules.BlocksMurder(targetIsShielded: false, shieldActive: true, medicIsDead: false, lostWhenMedicDies: false), "Autre joueur");
        Check.True(!MedicRules.BlocksMurder(targetIsShielded: true, shieldActive: false, medicIsDead: false, lostWhenMedicDies: false), "Bouclier en attente de réunion");
        Check.True(MedicRules.BlocksMurder(targetIsShielded: true, shieldActive: true, medicIsDead: true, lostWhenMedicDies: false), "Médecin mort, bouclier gardé (réglage)");
        Check.True(!MedicRules.BlocksMurder(targetIsShielded: true, shieldActive: true, medicIsDead: true, lostWhenMedicDies: true), "Médecin mort, bouclier perdu (défaut)");
        Check.True(MedicRules.BlocksMurder(targetIsShielded: true, shieldActive: true, medicIsDead: false, lostWhenMedicDies: true), "Médecin vivant, réglage sans effet");
        Check.True(MedicRules.IsAttack(killerId: 2, targetId: 5), "Tué par un autre : une attaque");
        Check.True(!MedicRules.IsAttack(killerId: 5, targetId: 5), "Shérif protégé qui se trompe de cible : il meurt, le bouclier ne l'arrête pas");
    }

    private static void SeesShield()
    {
        const ShieldActivation now = ShieldActivation.Instantly;
        Check.True(Sees(ShieldVisibility.Everyone, now, false), "Tout le monde : un joueur quelconque");
        Check.True(!Sees(ShieldVisibility.ShieldedAndMedic, now, false), "Protégé et Médecin : pas un joueur quelconque");
        Check.True(Sees(ShieldVisibility.ShieldedAndMedic, now, false, shielded: true), "Protégé et Médecin : le protégé");
        Check.True(!Sees(ShieldVisibility.Medic, now, false, shielded: true), "Médecin seul : pas le protégé");
        Check.True(Sees(ShieldVisibility.Medic, now, false, medic: true), "Médecin seul : le Médecin");
        Check.True(Sees(ShieldVisibility.Medic, now, false, dead: true), "Médecin seul : un fantôme quand même");
    }

    private static void SeesShieldAfterMeeting()
    {
        const ShieldActivation later = ShieldActivation.InstantlyVisibleAfterMeeting;
        Check.True(!Sees(ShieldVisibility.Everyone, later, meetingPassed: false), "Avant la réunion : caché aux autres");
        Check.True(!Sees(ShieldVisibility.Everyone, later, meetingPassed: false, shielded: true), "Avant la réunion : caché au protégé");
        Check.True(Sees(ShieldVisibility.Everyone, later, meetingPassed: false, medic: true), "Avant la réunion : le Médecin le voit");
        Check.True(Sees(ShieldVisibility.Everyone, later, meetingPassed: false, dead: true), "Avant la réunion : les fantômes le voient");
        Check.True(Sees(ShieldVisibility.Everyone, later, meetingPassed: true), "Après la réunion : visible");
        Check.True(!Sees(ShieldVisibility.Medic, later, meetingPassed: true), "Après la réunion : le réglage de visibilité s'applique");

        const ShieldActivation waiting = ShieldActivation.AfterMeeting;
        Check.True(!Sees(ShieldVisibility.Everyone, waiting, meetingPassed: false, shielded: true), "Bouclier qui attend la réunion : caché au protégé");
        Check.True(Sees(ShieldVisibility.Everyone, waiting, meetingPassed: false, medic: true), "Bouclier qui attend la réunion : le Médecin le voit");
        Check.True(Sees(ShieldVisibility.Everyone, waiting, meetingPassed: true), "Bouclier actif après la réunion : visible");
    }

    private static void SeesShieldAfterDelay()
    {
        bool After(float seconds, bool medic = false, bool shielded = false, bool dead = false, float delay = 15f) =>
            MedicRules.SeesShield(ShieldVisibility.ShieldedAndMedic, ShieldActivation.Instantly, false, seconds, delay, medic, shielded, dead);

        Check.True(!After(0f, shielded: true), "Protégé, à la pose : rien");
        Check.True(!After(14.9f, shielded: true), "Protégé, juste avant la fin du délai : rien");
        Check.True(After(15f, shielded: true), "Protégé, délai passé : visible");
        Check.True(After(0f, shielded: true, delay: 0f), "Délai à 0 : visible tout de suite");
        Check.True(After(0f, medic: true), "Médecin : tout de suite");
        Check.True(After(0f, dead: true), "Fantôme : tout de suite");
        Check.True(!After(100f), "Autre joueur vivant : jamais");
    }

    private static void Flash()
    {
        const float seconds = 0.6f;
        Check.Near(0f, FlashRules.Alpha(0f, seconds), 0.001, "Départ : transparent");
        Check.Near(FlashRules.MaxAlpha, FlashRules.Alpha(0.3f, seconds), 0.001, "Milieu : le plus fort");
        Check.Near(0f, FlashRules.Alpha(seconds, seconds), 0.001, "Fin : transparent");
        Check.Near(FlashRules.Alpha(0.5f, seconds), FlashRules.Alpha(FlashRules.Restart(0.5f, seconds), seconds), 0.001, "Relancé en redescendant : même opacité, sans saut");
        Check.Near(0.1f, FlashRules.Restart(0.1f, seconds), 0.001, "Relancé en montant : continue");

        // 35 clics en rafale, comme le 7 décembre, puis plus rien : l'écran redevient normal.
        var elapsed = 0f;
        for (var click = 0; click < 35; click++) elapsed = FlashRules.Restart(elapsed, seconds) + 0.15f;
        Check.True(elapsed < seconds, "Encore en cours au dernier clic");
        Check.Near(0f, FlashRules.Alpha(elapsed + seconds, seconds), 0.001, "Éteint au plus tard une durée après le dernier clic");
    }

    private static void SoundDue()
    {
        Check.True(FlashRules.SoundDue(12f, null), "Jamais joué : on joue");
        Check.True(!FlashRules.SoundDue(12.1f, 12f), "Un dixième de seconde après : pas relancé");
        Check.True(!FlashRules.SoundDue(12f + FlashRules.SoundGap - 0.01f, 12f), "Juste avant l'écart : pas relancé");
        Check.True(FlashRules.SoundDue(12f + FlashRules.SoundGap, 12f), "À l'écart : on rejoue");
        Check.True(FlashRules.SoundDue(3f, 12f), "Horloge repartie de zéro (nouvelle partie) : on joue");

        // 35 clics en 3,5 s : dix bruitages, pas trente-cinq.
        float? last = null;
        var played = 0;
        for (var click = 0; click < 35; click++)
        {
            var now = click * 0.1f;
            if (!FlashRules.SoundDue(now, last)) continue;
            last = now;
            played++;
        }

        Check.True(played >= 8 && played <= 10, $"Rafale de 35 clics : {played} bruitages");
    }

    private static void SeesAttempt()
    {
        Check.True(MedicRules.SeesAttempt(viewerIsKiller: true, false, false, false, medicSees: false, shieldedSees: false), "Le tueur, toujours");
        Check.True(MedicRules.SeesAttempt(false, false, false, viewerIsDead: true, medicSees: false, shieldedSees: false), "Un fantôme, toujours");
        Check.True(!MedicRules.SeesAttempt(false, viewerIsMedic: true, false, false, medicSees: false, shieldedSees: true), "Médecin non prévenu (défaut)");
        Check.True(MedicRules.SeesAttempt(false, viewerIsMedic: true, false, false, medicSees: true, shieldedSees: false), "Médecin prévenu (réglage)");
        Check.True(!MedicRules.SeesAttempt(false, false, viewerIsShielded: true, false, medicSees: true, shieldedSees: false), "Protégé non prévenu (défaut)");
        Check.True(MedicRules.SeesAttempt(false, false, viewerIsShielded: true, false, medicSees: false, shieldedSees: true), "Protégé prévenu (réglage)");
        Check.True(!MedicRules.SeesAttempt(false, false, false, false, medicSees: true, shieldedSees: true), "Un autre joueur vivant : jamais");

        // Le bruitage de refus : le tueur seul, même quand d'autres voient l'éclair.
        Check.True(MedicRules.HearsAttempt(viewerIsKiller: true), "Le tueur entend le bruitage");
        Check.True(!MedicRules.HearsAttempt(viewerIsKiller: false), "Médecin, protégé, fantôme ou autre : pas de bruitage");

        // Le délai du bouton de rôle : rendu au tueur, pour un coup qui n'a rien fait.
        Check.True(MedicRules.GivesButtonBack(viewerIsKiller: true, struckWithRoleButton: true), "Shérif ou Voleur arrêté par le bouclier : bouton rendu tout de suite");
        Check.True(!MedicRules.GivesButtonBack(viewerIsKiller: true, struckWithRoleButton: false), "Bouton Tuer du jeu : son délai n'est pas parti, rien à rendre");
        Check.True(!MedicRules.GivesButtonBack(viewerIsKiller: false, struckWithRoleButton: true), "Un autre joueur que le tueur : ses boutons ne bougent pas");
    }

    private static void SecondsSinceKill()
    {
        Check.Equal(12, MedicRules.SecondsSinceKill(now: 112.4f, killTime: 100f), "Arrondi vers le bas");
        Check.Equal(13, MedicRules.SecondsSinceKill(now: 112.5f, killTime: 100f), "Arrondi vers le haut");
        Check.Equal(0, MedicRules.SecondsSinceKill(now: 100f, killTime: 100.3f), "Jamais négatif");
    }

    private static bool Sees(ShieldVisibility visibility, ShieldActivation activation, bool meetingPassed, bool medic = false, bool shielded = false, bool dead = false) =>
        MedicRules.SeesShield(visibility, activation, meetingPassed, secondsSincePlaced: 60f, displayDelay: 0f, viewerIsMedic: medic, viewerIsShielded: shielded, viewerIsDead: dead);
}
