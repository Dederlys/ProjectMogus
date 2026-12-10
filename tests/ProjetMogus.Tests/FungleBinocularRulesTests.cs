using System;
using System.Collections.Generic;
using ProjetMogus.Features.Maps.Layout;

namespace ProjetMogus.Tests;

/// <summary>Jumelles de The Fungle : arbitrage par l'hôte, éjection, délai, reflet, zone vue, outil de développement.</summary>
public static class FungleBinocularRulesTests
{
    private const byte A = 1;
    private const byte B = 2;
    private const byte C = 3;
    private const BinocularPlayerStatus Alive = BinocularPlayerStatus.Alive;

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Jumelles : libres, le premier qui les demande les obtient ; une demande répétée les lui laisse", FirstComerGetsThem));
        tests.Add(("Jumelles : occupées, un second joueur lance le décompte ; un troisième est refusé", SecondStartsCountdown));
        tests.Add(("Jumelles : éjection à 0 s = jamais ; l'occupant les garde", NoEjection));
        tests.Add(("Jumelles : fin du décompte, demandeur vivant et près : l'occupant est éjecté et a seul un délai", EjectionAndCooldown));
        tests.Add(("Jumelles : décompte annulé si le demandeur meurt, part ou s'éloigne", CountdownCancelled));
        tests.Add(("Jumelles : occupant mort ou parti : libres, sans délai, décompte annulé", OccupantGone));
        tests.Add(("Jumelles : départ volontaire sans délai ; passage direct au joueur qui attend s'il est près", VoluntaryRelease));
        tests.Add(("Jumelles : réunion, tout est libéré, les délais d'éjection restent", MeetingFreesAll));
        tests.Add(("Jumelles : qui voit le reflet selon le camp et le réglage (neutres compris)", GlintAudienceRule));
        tests.Add(("Jumelles : reflet seulement pour un vivant, hors réunion, qui ne regarde pas et qui est dans la zone", GlintConditions));
        tests.Add(("Jumelles : image de la caméra (rectangle, marge) et taille d'après la caméra", ViewZone));
        tests.Add(("Jumelles : reflet dans le cadran (deux cercles), pas dans toute l'image", DialZone));
        tests.Add(("Jumelles : reflet après le délai, sans interruption, avec le même observateur", GlintDelay));
        tests.Add(("Jumelles : la vue commune ne dérive pas d'une ouverture à l'autre", NoDriftWhenOpening));
        tests.Add(("Jumelles : une vue hors de la limite de la carte est reconnue", BoundaryRule));
        tests.Add(("Jumelles : près de la console, envoi de la position, secondes affichées", SmallRules));
        tests.Add(("Outil des jumelles : le joueur de test réclame, reprend et rend au bon moment", DevTool));
    }

    private static void FirstComerGetsThem()
    {
        var arbiter = new BinocularArbiter();
        Check.Equal(BinocularRequestOutcome.Granted, arbiter.Request(A, 0f, 5f).Outcome, "A, jumelles libres");
        Check.Equal(A, arbiter.Occupant, "A les a");
        Check.Equal(BinocularRequestOutcome.AlreadyOccupant, arbiter.Request(A, 1f, 5f).Outcome, "A redemande");
        Check.Equal(A, arbiter.Occupant, "A les garde");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Requester, "Personne n'attend");
    }

    private static void SecondStartsCountdown()
    {
        var arbiter = new BinocularArbiter();
        arbiter.Request(A, 0f, 5f);
        var second = arbiter.Request(B, 10f, 5f);
        Check.Equal(BinocularRequestOutcome.CountdownStarted, second.Outcome, "B lance le décompte");
        Check.Near(5f, second.Seconds, 0.001, "Durée du décompte");
        Check.Equal(A, second.Occupant, "Occupant annoncé");
        Check.Near(15f, arbiter.CountdownEnd, 0.001, "Fin du décompte");
        Check.Equal(BinocularRequestOutcome.AlreadyWaiting, arbiter.Request(B, 12f, 5f).Outcome, "B redemande");
        Check.Near(15f, arbiter.CountdownEnd, 0.001, "Une demande répétée ne relance pas le décompte");
        Check.Equal(BinocularRequestOutcome.DeniedSomeoneWaiting, arbiter.Request(C, 12f, 5f).Outcome, "C pendant le décompte de B");
        Check.Equal(B, arbiter.Requester, "B reste le demandeur");
    }

    private static void NoEjection()
    {
        var arbiter = new BinocularArbiter();
        arbiter.Request(A, 0f, 0f);
        Check.Equal(BinocularRequestOutcome.DeniedBusy, arbiter.Request(B, 1f, 0f).Outcome, "Éjection coupée");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Requester, "Pas de décompte");
        Check.Equal(BinocularStepOutcome.Nothing, arbiter.Step(100f, Alive, Alive, true, 20f).Outcome, "Rien ne se passe");
        Check.Equal(A, arbiter.Occupant, "A les garde");
    }

    private static void EjectionAndCooldown()
    {
        var arbiter = new BinocularArbiter();
        arbiter.Request(A, 0f, 5f);
        arbiter.Request(B, 10f, 5f);
        Check.Equal(BinocularStepOutcome.Nothing, arbiter.Step(14.9f, Alive, Alive, true, 20f).Outcome, "Décompte pas fini");

        var step = arbiter.Step(15f, Alive, Alive, true, 20f);
        Check.Equal(BinocularStepOutcome.Ejected, step.Outcome, "Éjection");
        Check.Equal(A, step.Occupant, "A éjecté");
        Check.Equal(B, step.Requester, "B prend la place");
        Check.Near(20f, step.Cooldown, 0.001, "Délai de l'éjecté");
        Check.Equal(B, arbiter.Occupant, "B les a");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Requester, "Plus personne n'attend");

        Check.Near(20f, arbiter.CooldownLeft(A, 15f), 0.001, "Délai de A");
        Check.Near(0f, arbiter.CooldownLeft(B, 15f), 0.001, "Aucun délai pour B");
        var denied = arbiter.Request(A, 20f, 5f);
        Check.Equal(BinocularRequestOutcome.DeniedCooldown, denied.Outcome, "A trop tôt");
        Check.Near(15f, denied.Seconds, 0.001, "Délai restant");

        // B part de lui-même : aucun délai pour lui ; A peut reprendre une fois son délai fini.
        arbiter.Release(B, false, false);
        Check.Near(0f, arbiter.CooldownLeft(B, 40f), 0.001, "Départ volontaire : pas de délai");
        Check.Equal(BinocularRequestOutcome.DeniedCooldown, arbiter.Request(A, 34f, 5f).Outcome, "A encore en délai");
        Check.Equal(BinocularRequestOutcome.Granted, arbiter.Request(A, 35f, 5f).Outcome, "A après son délai");

        // Délai réglé à 0 : l'éjecté peut redemander tout de suite.
        var noCooldown = new BinocularArbiter();
        noCooldown.Request(A, 0f, 5f);
        noCooldown.Request(B, 0f, 5f);
        noCooldown.Step(5f, Alive, Alive, true, 0f);
        Check.Equal(BinocularRequestOutcome.CountdownStarted, noCooldown.Request(A, 5f, 5f).Outcome, "Sans délai, A réclame aussitôt");
    }

    private static void CountdownCancelled()
    {
        foreach (var (status, near, reason, label) in new[]
                 {
                     (BinocularPlayerStatus.Dead, true, BinocularEndReason.RequesterDead, "mort"),
                     (BinocularPlayerStatus.Gone, true, BinocularEndReason.RequesterGone, "parti"),
                     (Alive, false, BinocularEndReason.RequesterFar, "trop loin"),
                 })
        {
            var arbiter = new BinocularArbiter();
            arbiter.Request(A, 0f, 5f);
            arbiter.Request(B, 0f, 5f);
            var step = arbiter.Step(status == Alive ? 5f : 1f, Alive, status, near, 20f);
            Check.Equal(BinocularStepOutcome.Cancelled, step.Outcome, $"Demandeur {label}");
            Check.Equal(reason, step.Reason, $"Raison ({label})");
            Check.Equal(A, arbiter.Occupant, $"A les garde ({label})");
            Check.Equal(BinocularArbiter.Nobody, arbiter.Requester, $"Plus d'attente ({label})");
            Check.Near(0f, arbiter.CooldownLeft(A, 5f), 0.001, $"Pas de délai pour A ({label})");
        }

        // Le demandeur peut s'éloigner pendant le décompte : seule la fin compte.
        var walker = new BinocularArbiter();
        walker.Request(A, 0f, 5f);
        walker.Request(B, 0f, 5f);
        Check.Equal(BinocularStepOutcome.Nothing, walker.Step(3f, Alive, Alive, false, 20f).Outcome, "Loin avant la fin : rien");
        Check.Equal(BinocularStepOutcome.Ejected, walker.Step(5f, Alive, Alive, true, 20f).Outcome, "Revenu à temps");
    }

    private static void OccupantGone()
    {
        var arbiter = new BinocularArbiter();
        arbiter.Request(A, 0f, 5f);
        arbiter.Request(B, 0f, 5f);
        var step = arbiter.Step(1f, BinocularPlayerStatus.Dead, Alive, true, 20f);
        Check.Equal(BinocularStepOutcome.OccupantFreed, step.Outcome, "Occupant mort");
        Check.Equal(BinocularEndReason.OccupantDead, step.Reason, "Raison");
        Check.Equal(B, step.Requester, "Attente de B annulée avec");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Occupant, "Libres");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Requester, "Plus d'attente");
        Check.Near(0f, arbiter.CooldownLeft(A, 1f), 0.001, "Pas de délai");
        Check.Equal(BinocularRequestOutcome.Granted, arbiter.Request(B, 2f, 5f).Outcome, "B les prend ensuite");

        var gone = new BinocularArbiter();
        gone.Request(A, 0f, 5f);
        Check.Equal(BinocularEndReason.OccupantGone, gone.Step(1f, BinocularPlayerStatus.Gone, BinocularPlayerStatus.Gone, false, 20f).Reason, "Occupant parti");
    }

    private static void VoluntaryRelease()
    {
        var alone = new BinocularArbiter();
        alone.Request(A, 0f, 5f);
        Check.True(!alone.Release(B, true, true).WasOccupant, "B n'avait rien");
        var release = alone.Release(A, false, false);
        Check.True(release.WasOccupant, "A les avait");
        Check.Equal(BinocularArbiter.Nobody, release.HandedTo, "Personne n'attendait");
        Check.Equal(BinocularArbiter.Nobody, alone.Occupant, "Libres");
        Check.Near(0f, alone.CooldownLeft(A, 0f), 0.001, "Pas de délai");

        var handed = new BinocularArbiter();
        handed.Request(A, 0f, 5f);
        handed.Request(B, 0f, 5f);
        var toB = handed.Release(A, true, true);
        Check.Equal(B, toB.HandedTo, "Passées à B");
        Check.Equal(B, handed.Occupant, "B les a");
        Check.Near(0f, handed.CooldownLeft(A, 1f), 0.001, "Toujours pas de délai pour A");

        var far = new BinocularArbiter();
        far.Request(A, 0f, 5f);
        far.Request(B, 0f, 5f);
        var cancelled = far.Release(A, true, false);
        Check.Equal(B, cancelled.CancelledRequester, "Attente de B arrêtée");
        Check.Equal(BinocularEndReason.RequesterFar, cancelled.CancelReason, "B trop loin");
        Check.Equal(BinocularArbiter.Nobody, far.Occupant, "Libres");

        // Un éjecté qui ferme sa fenêtre après coup ne libère pas les jumelles du nouvel occupant.
        var late = new BinocularArbiter();
        late.Request(A, 0f, 5f);
        late.Request(B, 0f, 5f);
        late.Step(5f, Alive, Alive, true, 20f);
        Check.True(!late.Release(A, false, false).WasOccupant, "Départ de l'éjecté ignoré");
        Check.Equal(B, late.Occupant, "B les garde");
    }

    private static void MeetingFreesAll()
    {
        var arbiter = new BinocularArbiter();
        arbiter.Request(A, 0f, 5f);
        arbiter.Request(B, 0f, 5f);
        arbiter.Step(5f, Alive, Alive, true, 20f);
        arbiter.Request(C, 6f, 5f);
        var step = arbiter.Meeting();
        Check.Equal(BinocularStepOutcome.OccupantFreed, step.Outcome, "Réunion");
        Check.Equal(B, step.Occupant, "B les avait");
        Check.Equal(C, step.Requester, "C attendait");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Occupant, "Libres");
        Check.Equal(BinocularArbiter.Nobody, arbiter.Requester, "Plus d'attente");
        Check.True(arbiter.CooldownLeft(A, 10f) > 0f, "Le délai de A continue");
        Check.Equal(BinocularStepOutcome.Nothing, new BinocularArbiter().Meeting().Outcome, "Réunion sans personne aux jumelles");

        arbiter.Reset();
        Check.Near(0f, arbiter.CooldownLeft(A, 10f), 0.001, "Nouvelle partie : plus de délai");
    }

    private static void GlintAudienceRule()
    {
        Check.True(!FungleBinocularRules.AudienceIncludes(GlintAudience.Nobody, BinocularCamp.Impostor), "Personne");
        Check.True(FungleBinocularRules.AudienceIncludes(GlintAudience.Impostors, BinocularCamp.Impostor), "Imposteurs : imposteur");
        Check.True(!FungleBinocularRules.AudienceIncludes(GlintAudience.Impostors, BinocularCamp.Neutral), "Imposteurs : neutre");
        Check.True(!FungleBinocularRules.AudienceIncludes(GlintAudience.Impostors, BinocularCamp.Crewmate), "Imposteurs : équipier");
        Check.True(FungleBinocularRules.AudienceIncludes(GlintAudience.ImpostorsAndNeutrals, BinocularCamp.Impostor), "Imposteurs et neutres : imposteur");
        Check.True(FungleBinocularRules.AudienceIncludes(GlintAudience.ImpostorsAndNeutrals, BinocularCamp.Neutral), "Imposteurs et neutres : neutre");
        Check.True(!FungleBinocularRules.AudienceIncludes(GlintAudience.ImpostorsAndNeutrals, BinocularCamp.Crewmate), "Imposteurs et neutres : équipier");
        Check.True(FungleBinocularRules.AudienceIncludes(GlintAudience.Everyone, BinocularCamp.Crewmate), "Tout le monde : équipier");
        Check.True(FungleBinocularRules.AudienceIncludes(GlintAudience.Everyone, BinocularCamp.Neutral), "Tout le monde : neutre");
    }

    private static void GlintConditions()
    {
        const GlintAudience all = GlintAudience.Everyone;
        const BinocularCamp crew = BinocularCamp.Crewmate;
        Check.True(FungleBinocularRules.ShowsGlint(all, crew, alive: true, inMeeting: false, viewingHimself: false, insideOtherView: true), "Cas normal");
        Check.True(!FungleBinocularRules.ShowsGlint(all, crew, alive: false, false, false, true), "Mort");
        Check.True(!FungleBinocularRules.ShowsGlint(all, crew, true, inMeeting: true, false, true), "Réunion");
        Check.True(!FungleBinocularRules.ShowsGlint(all, crew, true, false, viewingHimself: true, true), "Regarde lui-même");
        Check.True(!FungleBinocularRules.ShowsGlint(all, crew, true, false, false, insideOtherView: false), "Hors zone");
        Check.True(!FungleBinocularRules.ShowsGlint(GlintAudience.Impostors, crew, true, false, false, true), "Camp non concerné");
    }

    private static void ViewZone()
    {
        var view = new BinocularView(10f, -5f, 4f, 2f);
        Check.True(view.Contains(10f, -5f, 0f), "Centre");
        Check.True(view.Contains(14f, -3f, 0f), "Coin exact");
        Check.True(!view.Contains(14.2f, -5f, 0f), "Juste à droite, sans marge");
        Check.True(view.Contains(14.2f, -5f, 0.3f), "Juste à droite, avec la marge");
        Check.True(!view.Contains(10f, -7.5f, 0.3f), "Trop bas même avec la marge");
        Check.True(!view.Contains(5.5f, -5f, 0.3f), "Trop à gauche");
        Check.True(new BinocularView(0f, 0f, -1f, -1f).Contains(0.5f, -0.5f, 0f), "Tailles négatives ramenées au positif");

        var (halfWidth, halfHeight) = FungleBinocularRules.ViewHalfSize(3f, 16f / 9f);
        Check.Near(3f, halfHeight, 0.001, "Demi-hauteur = taille orthographique");
        Check.Near(5.333, halfWidth, 0.001, "Demi-largeur 16/9");
        Check.Near(3f, FungleBinocularRules.ViewHalfSize(3f, 0f).HalfWidth, 0.001, "Format inconnu : carré");
    }

    private static void DialZone()
    {
        // Image de 8 x 8 (demi-taille 4), comme dans le jeu : cadran de 6,54 x 3,57.
        var view = new BinocularView(10f, -5f, 4f, 4f);
        Check.True(view.DialContains(10f, -5f), "Centre (les deux cercles se chevauchent)");
        Check.True(view.DialContains(13.2f, -5f), "Bord droit du cadran");
        Check.True(view.DialContains(6.8f, -5f), "Bord gauche du cadran");
        Check.True(!view.DialContains(13.4f, -5f), "Juste à droite du cadran");
        Check.True(view.DialContains(11.48f, -3.3f), "Haut du cercle droit");
        Check.True(!view.DialContains(11.48f, -3.1f), "Juste au-dessus du cercle droit");
        Check.True(!view.DialContains(10f, -3.5f), "Creux entre les deux cercles");
        Check.True(!view.DialContains(10f, -1.5f), "Dans l'image, caché par le cache");

        // Les reflets de la partie du 7 décembre (joueur, centre de l'image).
        Check.True(!new BinocularView(-1.19f, -4.50f, 4f, 4f).DialContains(-2.70f, -0.39f), "Vu par La Menace : à tort");
        Check.True(!new BinocularView(-1.72f, 3.16f, 4f, 4f).DialContains(-2.86f, -0.39f), "Vu par ZStorm : à tort");
    }

    private static void GlintDelay()
    {
        var timer = new GlintTimer();
        Check.True(!timer.Seen(A, 10f, 2f), "Vient d'entrer");
        Check.True(!timer.Seen(A, 11.9f, 2f), "Pas encore");
        Check.True(timer.Seen(A, 12f, 2f), "Délai écoulé");
        Check.True(timer.Seen(A, 20f, 2f), "Reste affiché");

        timer.Reset();
        Check.Near(0f, timer.Elapsed(21f), 0.001, "Sorti : remis à zéro");
        Check.True(!timer.Seen(A, 21f, 2f), "Revenu : repart de zéro");
        Check.True(!timer.Seen(B, 22.9f, 2f), "Autre observateur : repart de zéro");
        Check.True(!timer.Seen(B, 24f, 2f), "B depuis 1,1 s");
        Check.True(timer.Seen(B, 24.9f, 2f), "B depuis 2 s");
        Check.True(!timer.Seen(BinocularArbiter.Nobody, 30f, 0f), "Personne ne regarde");
        Check.True(timer.Seen(A, 30f, 0f), "Délai à 0 : tout de suite");
    }

    private static void NoDriftWhenOpening()
    {
        // La fenêtre part 8 plus bas et monte : la caméra, attachée à elle, monte d'autant.
        var (x, y) = (-2.49f, -0.40f);
        for (var opening = 0; opening < 10; opening++)
        {
            var placed = FungleBinocularRules.CameraDuringOpening(x, y, 0f, 8f);
            (x, y) = (placed.X, placed.Y + 8f);
        }

        Check.Near(-2.49, x, 0.001, "x inchangé après dix ouvertures");
        Check.Near(-0.40, y, 0.001, "y inchangé après dix ouvertures");
        Check.Near(3f, FungleBinocularRules.CameraDuringOpening(1f, 3f, 0f, 0f).Y, 0.001, "Fenêtre en place : rien à retirer");
    }

    private static void BoundaryRule()
    {
        // Limite de The Fungle, simplifiée à partir du relevé des fichiers du jeu.
        var contour = new List<(float X, float Y)>
        {
            (25.16f, -4.11f), (22.99f, -14.96f), (9.93f, -19.22f), (-10.04f, -17.33f), (-25.73f, -8.88f), (-26.13f, 1.41f),
            (-16.42f, 11.78f), (-9.72f, 16.77f), (4.06f, 8.46f), (4.25f, -1.64f), (11.98f, -4.99f), (25.03f, -4.93f),
        };
        Check.True(FungleBinocularRules.InsideBoundary(contour, -3.22f, -1.65f), "Position de départ du jeu");
        Check.True(FungleBinocularRules.InsideBoundary(contour, -2.19f, 8.50f), "Haut de la carte");
        Check.True(!FungleBinocularRules.InsideBoundary(contour, 17.89f, 19.95f), "Première sortie du 7 décembre");
        Check.True(!FungleBinocularRules.InsideBoundary(contour, -61.84f, 89.48f), "Vue toute rouge du 7 décembre");
        Check.True(!FungleBinocularRules.InsideBoundary(contour, 15f, 5f), "Creux du contour, au-dessus de la jungle");
        Check.True(FungleBinocularRules.InsideBoundary(new List<(float X, float Y)>(), 500f, 500f), "Contour inconnu : pas de refus");
    }

    private static void SmallRules()
    {
        Check.True(FungleBinocularRules.IsNear(1f, 1f), "À la distance d'usage");
        Check.True(FungleBinocularRules.IsNear(1.2f, 1f), "Dans la tolérance");
        Check.True(!FungleBinocularRules.IsNear(1.5f, 1f), "Trop loin");

        Check.True(FungleBinocularRules.ShouldSendMove(0.5f, 0.25f), "A bougé, assez attendu");
        Check.True(!FungleBinocularRules.ShouldSendMove(0.01f, 5f), "Presque immobile");
        Check.True(!FungleBinocularRules.ShouldSendMove(1f, 0.1f), "Trop tôt");

        Check.Equal(5, FungleBinocularRules.SecondsShown(5f), "5 s pile");
        Check.Equal(5, FungleBinocularRules.SecondsShown(4.2f), "4,2 s : 5 affiché");
        Check.Equal(1, FungleBinocularRules.SecondsShown(0.1f), "0,1 s : 1 affiché");
        Check.Equal(0, FungleBinocularRules.SecondsShown(-1f), "Fini");

        Check.Near(20f, FungleBinocularRules.ButtonCooldownTotal(20f, 20f), 0.001, "Éjection : délai complet, bouton plein");
        Check.Near(20f, FungleBinocularRules.ButtonCooldownTotal(12f, 20f), 0.001, "Refus en cours de délai : remplissage sur 20 s");
        Check.Near(30f, FungleBinocularRules.ButtonCooldownTotal(30f, 20f), 0.001, "Réglage baissé depuis : le reste annoncé sert de total");
        Check.Near(8f, FungleBinocularRules.ButtonCooldownTotal(8f, 0f), 0.001, "Réglage à 0 : le reste annoncé");
    }

    private static void DevTool()
    {
        DevBinocularAction Decide(DevBinocularMode mode, bool host = false, bool test = false, bool free = false, bool waiting = false, bool lastHost = false, bool done = false, float since = 100f) =>
            DevBinocularRules.Decide(mode, host, test, free, waiting, lastHost, done, since);

        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.Off, host: true), "Coupé");
        Check.Equal(DevBinocularAction.TestRequests, Decide(DevBinocularMode.TestClaims, host: true), "Réclame pendant que l'hôte regarde");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestClaims, host: true, since: 1f), "Pas tout de suite");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestClaims, host: true, done: true), "Une fois par tour");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestClaims, host: true, waiting: true), "Décompte déjà en cours");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestClaims, free: true, lastHost: true), "Réclame : rien si libres");

        Check.Equal(DevBinocularAction.TestRequests, Decide(DevBinocularMode.TestTakesAfterYou, free: true, lastHost: true), "Reprend après l'hôte");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestTakesAfterYou, free: true, lastHost: false), "Pas après quelqu'un d'autre");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestTakesAfterYou, free: true, lastHost: true, since: 1f), "Pas tout de suite");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestTakesAfterYou, host: true), "Reprend : rien pendant que l'hôte regarde");

        Check.Equal(DevBinocularAction.TestReleases, Decide(DevBinocularMode.TestClaims, test: true, since: DevBinocularRules.HoldFor), "Rend après le temps de garde");
        Check.Equal(DevBinocularAction.None, Decide(DevBinocularMode.TestTakesAfterYou, test: true, since: 5f), "Garde encore");
    }
}
