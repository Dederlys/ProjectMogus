using System;
using System.Collections.Generic;
using ProjetMogus.Features.Misc;

namespace ProjetMogus.Tests;

/// <summary>Dézoom des fantômes et bouclier de début de partie (demandes du 19 décembre 2026).</summary>
public static class GhostZoomAndFirstShieldTests
{
    private static readonly (byte PlayerId, int ClientId, string Name)[] Players =
    {
        (0, 11, "Kae"),
        (1, 12, "Maot"),
        (2, 13, "ZStorm"),
    };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Dézoom : équipiers et neutres morts seulement, hors réunion, réglage actif", ZoomAllowed));
        tests.Add(("Dézoom : « − » jusqu'à la carte entière, « + » seulement quand la vue est éloignée", ZoomButtons));
        tests.Add(("Dézoom : crans de la vue, carte entière vue d'où que soit le fantôme, interface agrandie d'autant", ZoomSizes));
        tests.Add(("Dézoom : mode tâche tant qu'une tâche est ouverte ou se ferme, en vue éloignée seulement", ZoomTaskMode));
        tests.Add(("Bouclier de début : choix selon le réglage", ShieldPick));
        tests.Add(("Bouclier de début : joueur retrouvé d'une partie à l'autre malgré un autre numéro", ShieldFind));
        tests.Add(("Bouclier de début : arrête les meurtres d'un autre joueur tant qu'il dure", ShieldBlocks));
        tests.Add(("Bouclier de début : le décompte ne s'arrête pas, réunion comprise", ShieldTick));
        tests.Add(("Bouclier de début : teintes de l'arc-en-ciel dans les bornes", ShieldHue));
    }

    private static void ZoomAllowed()
    {
        Check.True(GhostZoomRules.Allowed(optionEnabled: true, inGame: true, isDead: true, isImpostor: false, meetingOrExile: false), "Équipier ou neutre mort, en manche");
        Check.True(!GhostZoomRules.Allowed(optionEnabled: true, inGame: true, isDead: true, isImpostor: true, meetingOrExile: false), "Imposteur mort : il sabote encore");
        Check.True(!GhostZoomRules.Allowed(optionEnabled: true, inGame: true, isDead: false, isImpostor: false, meetingOrExile: false), "Joueur vivant");
        Check.True(!GhostZoomRules.Allowed(optionEnabled: true, inGame: true, isDead: true, isImpostor: false, meetingOrExile: true), "Réunion ou éjection");
        Check.True(!GhostZoomRules.Allowed(optionEnabled: false, inGame: true, isDead: true, isImpostor: false, meetingOrExile: false), "Réglage coupé");
        Check.True(!GhostZoomRules.Allowed(optionEnabled: true, inGame: false, isDead: true, isImpostor: false, meetingOrExile: false), "Dans le salon");
        Check.Equal("le joueur est imposteur (il sabote encore)", GhostZoomRules.WhyNot(true, true, true, true, false), "Raison du journal");
    }

    private static void ZoomButtons()
    {
        const int levels = 4;
        Check.True(GhostZoomRules.ShowsOut(true, GhostZoomRules.Base, levels), "« − » à la vue du jeu");
        Check.True(!GhostZoomRules.ShowsIn(true, GhostZoomRules.Base), "Pas de « + » à la vue du jeu");
        Check.True(GhostZoomRules.ShowsOut(true, 2, levels) && GhostZoomRules.ShowsIn(true, 2), "Les deux à un cran intermédiaire");
        Check.True(!GhostZoomRules.ShowsOut(true, 3, levels), "Plus de « − » à la carte entière");
        Check.True(GhostZoomRules.ShowsIn(true, 3), "« + » à la carte entière");
        Check.True(!GhostZoomRules.ShowsOut(false, GhostZoomRules.Base, levels) && !GhostZoomRules.ShowsIn(false, 3), "Aucun bouton si ce n'est pas permis");
        Check.True(!GhostZoomRules.ShowsOut(true, GhostZoomRules.Base, 1), "Tailles pas encore lues : pas de « − »");

        Check.Equal(1, GhostZoomRules.Out(GhostZoomRules.Base, levels), "« − » : un cran plus loin");
        Check.Equal(3, GhostZoomRules.Out(2, levels), "« − » : dernier cran, la carte entière");
        Check.Equal(3, GhostZoomRules.Out(3, levels), "« − » ne va pas plus loin");
        Check.Equal(2, GhostZoomRules.In(3), "« + » : un cran plus près");
        Check.Equal(GhostZoomRules.Base, GhostZoomRules.In(1), "« + » : retour à la vue du jeu");
        Check.Equal(GhostZoomRules.Base, GhostZoomRules.In(GhostZoomRules.Base), "« + » ne va pas plus près");

        Check.Equal("carte entière", GhostZoomRules.Name(3, levels), "Nom du dernier niveau");
        Check.Equal("vue éloignée, cran 1", GhostZoomRules.Name(1, levels), "Nom d'un cran intermédiaire");
    }

    private static void ZoomTaskMode()
    {
        Check.True(GhostZoomRules.TaskMode(farView: true, taskOpen: true, windowStillThere: true), "Tâche ouverte en vue éloignée : mode tâche");
        Check.True(GhostZoomRules.TaskMode(farView: true, taskOpen: true, windowStillThere: false), "Tâche qui vient de s'ouvrir, fenêtre pas encore suivie : mode tâche");
        Check.True(GhostZoomRules.TaskMode(farView: true, taskOpen: false, windowStillThere: true), "Tâche qui se ferme, fenêtre encore à l'écran : mode tâche gardé");
        Check.True(!GhostZoomRules.TaskMode(farView: true, taskOpen: false, windowStillThere: false), "Tâche fermée et fenêtre disparue : retour à la vue éloignée");
        Check.True(!GhostZoomRules.TaskMode(farView: false, taskOpen: true, windowStillThere: true), "Vue du jeu : jamais de mode tâche");
    }

    private static void ZoomSizes()
    {
        const float aspect = 16f / 9f;

        // La vue est centrée sur le fantôme : il faut la carte entière de chaque côté de lui.
        // Carte de 40 sur 24 : la hauteur commande, 24 × 1,05 = 25,2.
        Check.Near(25.2f, GhostZoomRules.WholeMapSize(3f, 40f, 24f, aspect), 0.001f, "Carte entière, la hauteur commande");

        // Carte de 64 sur 20 : la largeur commande, 64 / (16/9) × 1,05 = 37,8.
        Check.Near(37.8f, GhostZoomRules.WholeMapSize(3f, 64f, 20f, aspect), 0.001f, "Carte entière, la largeur commande");
        Check.Near(6f, GhostZoomRules.WholeMapSize(3f, 4f, 4f, aspect), 0.001f, "Carte minuscule : au moins un cran");
        Check.Near(GhostZoomRules.MaxSize, GhostZoomRules.WholeMapSize(3f, 500f, 500f, aspect), 0.001f, "Carte immense : plafond");
        Check.Near(12f, GhostZoomRules.WholeMapSize(3f, 0f, 0f, aspect), 0.001f, "Carte de taille inconnue : deux crans");

        var sizes = GhostZoomRules.Sizes(3f, 40f, 24f, aspect);
        Check.Equal(4, sizes.Length, "Carte de 40 sur 24 : vue du jeu, deux crans, carte entière (24 trop proche de 25,2 : sauté)");
        Check.Near(3f, sizes[0], 0.001f, "Vue du jeu");
        Check.Near(6f, sizes[1], 0.001f, "Premier cran : deux fois plus loin");
        Check.Near(12f, sizes[2], 0.001f, "Deuxième cran");
        Check.Near(25.2f, sizes[3], 0.001f, "Dernier cran : la carte entière");

        Check.Equal(3, GhostZoomRules.Sizes(3f, 0f, 0f, aspect).Length, "Carte inconnue : vue du jeu, 6, 12");
        Check.Equal(2, GhostZoomRules.Sizes(3f, 4f, 4f, aspect).Length, "Carte minuscule : vue du jeu et un cran");
        Check.Near(3f, GhostZoomRules.Sizes(0f, 0f, 0f, aspect)[0], 0.001f, "Vue du jeu illisible : taille habituelle");

        // L'interface et la fenêtre d'une tâche sont agrandies d'autant que la vue s'éloigne :
        // elles gardent leur taille à l'écran, la tâche se fait sans quitter la vue éloignée.
        Check.Near(4f, GhostZoomRules.HudScale(12f, 3f), 0.001f, "Vue quatre fois plus loin : interface quatre fois plus grande");
        Check.Near(1f, GhostZoomRules.HudScale(3f, 3f), 0.001f, "Vue du jeu : interface inchangée");
        Check.Near(1f, GhostZoomRules.HudScale(12f, 0f), 0.001f, "Taille illisible : interface inchangée");
    }

    private static void ShieldPick()
    {
        Check.True(FirstShieldRules.Pick(FirstShieldMode.Nobody, (12, "Maot"), Players, _ => 0) == null, "« Personne » : pas de bouclier");
        Check.True(FirstShieldRules.Pick(FirstShieldMode.FirstDead, (12, "Maot"), Players, _ => 0) == 1, "Premier mort de la partie précédente");
        Check.True(FirstShieldRules.Pick(FirstShieldMode.FirstDead, null, Players, _ => 0) == null, "Première partie du salon : personne");
        Check.True(FirstShieldRules.Pick(FirstShieldMode.FirstDead, (99, "Parti"), Players, _ => 0) == null, "Le premier mort est parti : personne");
        Check.True(FirstShieldRules.Pick(FirstShieldMode.Random, null, Players, _ => 2) == 2, "Au hasard : le joueur tiré");
        Check.True(FirstShieldRules.Pick(FirstShieldMode.Random, null, Players, _ => 7) == 2, "Tirage hors bornes : ramené au dernier joueur");
        Check.True(FirstShieldRules.Pick(FirstShieldMode.Random, null, Array.Empty<(byte, int, string)>(), _ => 0) == null, "Aucun joueur");
    }

    // Séance du 19 décembre 2026 : les numéros de joueur changent à chaque retour au salon.
    private static void ShieldFind()
    {
        var next = new (byte PlayerId, int ClientId, string Name)[] { (0, 13, "ZStorm"), (1, 11, "Kae"), (2, 12, "Maot") };
        Check.True(FirstShieldRules.Find((12, "Maot"), next) == 2, "Même connexion et même pseudo, autre numéro de joueur");

        var tests = new (byte PlayerId, int ClientId, string Name)[] { (0, 5, "Hôte"), (1, -1, "Test 1"), (2, -1, "Test 2") };
        Check.True(FirstShieldRules.Find((-1, "Test 2"), tests) == 2, "Joueurs de test : même connexion, le pseudo tranche");
        Check.True(FirstShieldRules.Find((40, "Kae"), next) == 1, "Autre connexion mais pseudo unique");

        var twins = new (byte PlayerId, int ClientId, string Name)[] { (0, 1, "Kae"), (1, 2, "Kae") };
        Check.True(FirstShieldRules.Find((40, "Kae"), twins) == null, "Deux joueurs du même pseudo, aucune connexion connue : personne");
        Check.True(FirstShieldRules.Find((2, "Kae"), twins) == 1, "Deux joueurs du même pseudo : la connexion tranche");
    }

    private static void ShieldBlocks()
    {
        Check.True(FirstShieldRules.Stands(hasShielded: true, secondsLeft: 12f, shieldedAliveAndPresent: true), "Bouclier en cours");
        Check.True(!FirstShieldRules.Stands(hasShielded: true, secondsLeft: 0f, shieldedAliveAndPresent: true), "Durée écoulée");
        Check.True(!FirstShieldRules.Stands(hasShielded: true, secondsLeft: 12f, shieldedAliveAndPresent: false), "Protégé mort (vote) ou parti");
        Check.True(!FirstShieldRules.Stands(hasShielded: false, secondsLeft: 12f, shieldedAliveAndPresent: true), "Personne de protégé");

        Check.True(FirstShieldRules.Blocks(targetIsShielded: true, stands: true, selfInflicted: false), "Meurtre par un autre joueur : arrêté");
        Check.True(!FirstShieldRules.Blocks(targetIsShielded: true, stands: true, selfInflicted: true), "Shérif protégé qui se trompe, chagrin d'un amoureux : pas arrêté");
        Check.True(!FirstShieldRules.Blocks(targetIsShielded: true, stands: false, selfInflicted: false), "Bouclier fini");
        Check.True(!FirstShieldRules.Blocks(targetIsShielded: false, stands: true, selfInflicted: false), "Autre cible");

        // Partie finie avant la fin de la durée : le bouclier ne passe pas au salon ni à la partie suivante.
        Check.True(FirstShieldRules.KeepsShield(gameMapPresent: true), "Pendant la partie : le bouclier reste");
        Check.True(!FirstShieldRules.KeepsShield(gameMapPresent: false), "Au salon : oublié, même s'il lui restait du temps");
    }

    private static void ShieldTick()
    {
        Check.Near(79.5f, FirstShieldRules.Tick(80f, 0.5f), 0.001f, "Le temps s'écoule, en manche comme en réunion");
        Check.Near(0f, FirstShieldRules.Tick(0.2f, 0.5f), 0.001f, "Jamais négatif");
        Check.Near(80f, FirstShieldRules.Tick(80f, -1f), 0.001f, "Écart de temps négatif ignoré");
    }

    private static void ShieldHue()
    {
        Check.Equal(0, FirstShieldRules.HueIndex(0f), "Départ");
        Check.Equal(FirstShieldRules.HueSteps / 2, FirstShieldRules.HueIndex(FirstShieldRules.HuePeriod / 2f), "Mi-tour");
        Check.Equal(0, FirstShieldRules.HueIndex(FirstShieldRules.HuePeriod * 3f), "Tour complet : retour au départ");
        for (var time = 0f; time < 10f; time += 0.013f)
        {
            var index = FirstShieldRules.HueIndex(time);
            Check.True(index >= 0 && index < FirstShieldRules.HueSteps, $"Teinte dans les bornes à {time:0.000} s");
        }
    }
}
