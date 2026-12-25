using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Victoire d'un neutre reprise par le nouvel hôte quand l'hôte tombe au moment de l'annoncer.</summary>
public static class PendingWinRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Victoire en attente : le nouvel hôte l'annonce après le temps laissé à l'ancien, partie en cours", NewHostAnnounces));
        tests.Add(("Victoire en attente : jamais annoncée deux fois par le même jeu, ni par un joueur qui n'est pas l'hôte", OnlyOnceAndOnlyHost));
        tests.Add(("Victoire en attente : oubliée quand elle est trop ancienne ou que la partie est finie", ExpiresOrGameOver));
    }

    private static void NewHostAnnounces()
    {
        var after = PendingWinRules.GraceSeconds;
        Check.True(PendingWinRules.NewHostAnnounces(amHost: true, announcedHere: false, secondsSinceNoted: after, gameRunning: true), "Devenu hôte, délai écoulé");
        Check.True(PendingWinRules.NewHostAnnounces(amHost: true, announcedHere: false, secondsSinceNoted: after + 10f, gameRunning: true), "Devenu hôte dix secondes plus tard");
        Check.True(!PendingWinRules.NewHostAnnounces(amHost: true, announcedHere: false, secondsSinceNoted: after - 0.5f, gameRunning: true), "Trop tôt : l'annonce de l'ancien hôte peut encore arriver");
    }

    private static void OnlyOnceAndOnlyHost()
    {
        var after = PendingWinRules.GraceSeconds + 1f;
        Check.True(!PendingWinRules.NewHostAnnounces(amHost: true, announcedHere: true, secondsSinceNoted: after, gameRunning: true), "Hôte qui l'a déjà annoncée");
        Check.True(!PendingWinRules.NewHostAnnounces(amHost: false, announcedHere: false, secondsSinceNoted: after, gameRunning: true), "Pas l'hôte");
    }

    private static void ExpiresOrGameOver()
    {
        var after = PendingWinRules.GraceSeconds + 1f;
        Check.True(!PendingWinRules.NewHostAnnounces(amHost: true, announcedHere: false, secondsSinceNoted: after, gameRunning: false), "Partie finie entre-temps");
        Check.True(!PendingWinRules.Expired(PendingWinRules.MaxAgeSeconds), "Pas encore trop ancienne à la limite");
        Check.True(PendingWinRules.Expired(PendingWinRules.MaxAgeSeconds + 0.1f), "Trop ancienne juste après la limite");
        Check.True(!PendingWinRules.NewHostAnnounces(amHost: true, announcedHere: false, secondsSinceNoted: PendingWinRules.MaxAgeSeconds + 1f, gameRunning: true), "Devenu hôte bien plus tard : la partie continue");
        Check.True(PendingWinRules.GraceSeconds < PendingWinRules.MaxAgeSeconds, "Le temps laissé à l'hôte est plus court que la durée de garde");
    }
}
