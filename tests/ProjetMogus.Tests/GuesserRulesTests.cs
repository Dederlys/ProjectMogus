using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Guesser;

namespace ProjetMogus.Tests;

/// <summary>Devin : issue d'une devinette, quand et qui il peut viser, liste des rôles, pages, votes rendus.</summary>
public static class GuesserRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Devin : juste, la cible meurt ; faux, le Devin meurt", Resolve));
        tests.Add(("Devin : tire vivant, avec un tir restant, vote ouvert, une fois par réunion sauf réglage", CanShoot));
        tests.Add(("Devin : vise un autre joueur vivant qui n'est pas imposteur", CanTarget));
        tests.Add(("Devin : liste des rôles sans le sien ni les fantômes, avec les rôles de base et ceux qui peuvent apparaître", IsListed));
        tests.Add(("Devin : le bouclier du Médecin n'arrête la devinette que si le réglage le dit", ShieldBlocks));
        tests.Add(("Devin : liste défilante au-delà de 15 rôles, tous atteignables ; arrêt sur une rangée entière ; barre", Scroll));
        tests.Add(("Devin : faire défiler la liste ne tire jamais", ScrollIsNotAClick));
        tests.Add(("Devin : seuls les votes contre le mort sont rendus", VoteIsReturned));
        tests.Add(("Devin : noms lisibles sur fond blanc, couleurs claires assombries sans changer de teinte", ReadableOnWhite));
        tests.Add(("Devin gentil : même fonctionnement que le maléfique, mais il vise aussi les imposteurs et a son propre nombre de tirs", NiceGuesser));
    }

    private static void ReadableOnWhite()
    {
        Check.Equal((1f, 0f, 0f), NamePanelRules.ReadableOnWhite(1f, 0f, 0f), "Rouge : déjà lisible, inchangé");
        Check.Equal((0f, 0f, 0f), NamePanelRules.ReadableOnWhite(0f, 0f, 0f), "Noir : inchangé");
        foreach (var (r, g, b, name) in new[] { (1f, 1f, 1f, "blanc"), (1f, 1f, 0f, "jaune"), (0.55f, 1f, 1f, "cyan"), (0.97f, 0.8f, 0.27f, "or") })
        {
            var (red, green, blue) = NamePanelRules.ReadableOnWhite(r, g, b);
            Check.True(NamePanelRules.ContrastWithWhite(red, green, blue) >= NamePanelRules.MinContrast, $"{name} : lisible une fois assombri");
            Check.True(red < r || r == 0f, $"{name} : assombri");
            Check.True(Math.Abs((red * g) - (green * r)) < 0.001f && Math.Abs((blue * g) - (green * b)) < 0.001f, $"{name} : même teinte");
        }
    }

    private static void NiceGuesser()
    {
        Check.Equal(GuesserKind.Evil, GuesserRules.KindOf(isEvilGuesser: true, isNiceGuesser: false), "Devin maléfique reconnu");
        Check.Equal(GuesserKind.Nice, GuesserRules.KindOf(isEvilGuesser: false, isNiceGuesser: true), "Devin gentil reconnu");
        Check.Equal(GuesserKind.None, GuesserRules.KindOf(false, false), "Un autre rôle : pas de Devin");

        Check.Equal(2, GuesserRules.ShotsFor(GuesserKind.Evil, evilShots: 2, niceShots: 5), "Tirs du maléfique");
        Check.Equal(5, GuesserRules.ShotsFor(GuesserKind.Nice, evilShots: 2, niceShots: 5), "Tirs du gentil, réglage à part");
        Check.Equal(0, GuesserRules.ShotsFor(GuesserKind.None, 2, 5), "Pas de Devin : aucun tir");

        Check.True(GuesserRules.CanTarget(GuesserKind.Nice, targetIsAlive: true, targetIsSelf: false, targetIsImpostor: true, evilCanGuessImpostors: false), "Le gentil peut viser un imposteur, quel que soit le réglage du maléfique");
        Check.True(GuesserRules.CanTarget(GuesserKind.Nice, true, false, targetIsImpostor: false, false), "Le gentil peut viser un coéquipier");
        Check.True(!GuesserRules.CanTarget(GuesserKind.Nice, true, targetIsSelf: true, false, true), "Pas lui-même");
        Check.True(!GuesserRules.CanTarget(GuesserKind.Nice, targetIsAlive: false, false, false, true), "Pas un mort");
        Check.True(GuesserRules.CanTarget(GuesserKind.Evil, true, false, targetIsImpostor: true, evilCanGuessImpostors: true), "Le maléfique peut viser un coéquipier imposteur (défaut, comme Better Other Roles)");
        Check.True(!GuesserRules.CanTarget(GuesserKind.Evil, true, false, targetIsImpostor: true, evilCanGuessImpostors: false), "Réglage décoché : le maléfique épargne ses coéquipiers imposteurs");
        Check.True(GuesserRules.CanTarget(GuesserKind.Evil, true, false, targetIsImpostor: false, evilCanGuessImpostors: false), "Réglage décoché : il vise toujours un équipier");
        Check.True(!GuesserRules.CanTarget(GuesserKind.Evil, true, targetIsSelf: true, true, true), "Le maléfique ne se vise jamais lui-même");
        Check.True(!GuesserRules.CanTarget(GuesserKind.None, true, false, false, true), "Sans rôle de Devin : aucune cible");

        Check.Equal("Devin gentil", GuesserRules.Label(GuesserKind.Nice), "Libellé du journal");
    }

    private static void Resolve()
    {
        Check.Equal(GuessOutcome.TargetDies, GuesserRules.Resolve(guessedRole: 103, actualRole: 103), "Bon rôle");
        Check.Equal(GuessOutcome.GuesserDies, GuesserRules.Resolve(guessedRole: 103, actualRole: 0), "Mauvais rôle");
        Check.Equal(GuessOutcome.TargetDies, GuesserRules.Resolve(guessedRole: 0, actualRole: 0), "Simple équipier annoncé équipier");
    }

    private static void CanShoot()
    {
        Check.True(GuesserRules.CanShoot(guesserIsAlive: true, shotsLeft: 2, shotThisMeeting: false, multipleShots: false, votingOpen: true), "Cas normal");
        Check.True(!GuesserRules.CanShoot(guesserIsAlive: false, shotsLeft: 2, shotThisMeeting: false, multipleShots: false, votingOpen: true), "Devin mort");
        Check.True(!GuesserRules.CanShoot(guesserIsAlive: true, shotsLeft: 0, shotThisMeeting: false, multipleShots: true, votingOpen: true), "Plus de tir");
        Check.True(!GuesserRules.CanShoot(guesserIsAlive: true, shotsLeft: 2, shotThisMeeting: false, multipleShots: false, votingOpen: false), "Vote pas ouvert");
        Check.True(!GuesserRules.CanShoot(guesserIsAlive: true, shotsLeft: 1, shotThisMeeting: true, multipleShots: false, votingOpen: true), "Déjà tiré dans cette réunion");
        Check.True(GuesserRules.CanShoot(guesserIsAlive: true, shotsLeft: 1, shotThisMeeting: true, multipleShots: true, votingOpen: true), "Déjà tiré, plusieurs tirs permis");

        // Réglage « ∞ » : les tirs ne sont pas comptés, mais la règle d'un tir par réunion tient.
        Check.Equal(GuesserRules.Unlimited, GuesserRules.StartingShots(0), "Réglage à 0 : sans limite");
        Check.Equal(2, GuesserRules.StartingShots(2), "Réglage à 2, le défaut de Better Other Roles : 2 tirs");
        Check.Equal(15, GuesserRules.StartingShots(15), "Réglage au maximum");
        Check.Equal(1, GuesserRules.AfterShot(2), "Un tir de moins après une devinette");
        Check.Equal(0, GuesserRules.AfterShot(1), "Dernier tir consommé");
        Check.Equal(0, GuesserRules.AfterShot(0), "Jamais sous zéro");
        Check.Equal(GuesserRules.Unlimited, GuesserRules.AfterShot(GuesserRules.Unlimited), "Sans limite : rien n'est décompté");
        Check.True(GuesserRules.CanShoot(true, GuesserRules.Unlimited, shotThisMeeting: false, multipleShots: false, votingOpen: true), "Sans limite : il peut tirer");
        Check.True(!GuesserRules.CanShoot(true, GuesserRules.Unlimited, shotThisMeeting: true, multipleShots: false, votingOpen: true), "Sans limite : toujours un seul tir par réunion");
        Check.True(!GuesserRules.CanShoot(false, GuesserRules.Unlimited, false, false, true), "Sans limite, mais mort : plus de tir");
        Check.Equal("illimités", GuesserRules.ShotsText(GuesserRules.Unlimited), "Journal : sans limite");
        Check.Equal("2", GuesserRules.ShotsText(2), "Journal : nombre de tirs");
    }

    private static void CanTarget()
    {
        Check.True(GuesserRules.CanTarget(targetIsAlive: true, targetIsSelf: false, targetIsTeammate: false), "Cas normal");
        Check.True(!GuesserRules.CanTarget(targetIsAlive: false, targetIsSelf: false, targetIsTeammate: false), "Cible morte");
        Check.True(!GuesserRules.CanTarget(targetIsAlive: true, targetIsSelf: true, targetIsTeammate: true), "Soi-même");
        Check.True(!GuesserRules.CanTarget(targetIsAlive: true, targetIsSelf: false, targetIsTeammate: true), "Coéquipier imposteur");
    }

    private static void IsListed()
    {
        Check.True(GuesserRules.IsListed(isOwnRole: false, isGhostRole: false, isBaseRole: true, count: 0, chance: 0, givenByTestTool: false), "Rôle de base, toujours");
        Check.True(GuesserRules.IsListed(false, false, false, count: 1, chance: 50, givenByTestTool: false), "Rôle qui peut apparaître");
        Check.True(!GuesserRules.IsListed(false, false, false, count: 0, chance: 100, givenByTestTool: false), "Nombre à zéro");
        Check.True(!GuesserRules.IsListed(false, false, false, count: 1, chance: 0, givenByTestTool: false), "Chance à zéro");
        Check.True(GuesserRules.IsListed(false, false, false, count: 0, chance: 0, givenByTestTool: true), "Donné par l'outil de test");
        Check.True(!GuesserRules.IsListed(isOwnRole: true, false, false, count: 1, chance: 100, givenByTestTool: true), "Son propre rôle, jamais");
        Check.True(!GuesserRules.IsListed(false, isGhostRole: true, false, count: 1, chance: 100, givenByTestTool: false), "Rôle de fantôme, jamais");
        // Devin gentil : son propre rôle est exclu (isOwnRole), le Devin maléfique est listé s'il peut apparaître, et inversement.
        Check.True(GuesserRules.IsListed(isOwnRole: false, false, false, count: 1, chance: 30, givenByTestTool: false), "Devin maléfique listé pour le Devin gentil, et Devin gentil listé pour le maléfique, s'ils peuvent apparaître");
        Check.True(!GuesserRules.IsListed(false, false, false, count: 0, chance: 0, givenByTestTool: false), "Devin gentil absent de la partie : pas dans la liste du maléfique");
        Check.True(GuesserRules.IsListed(false, false, false, count: 0, chance: 0, givenByTestTool: true), "Devin gentil donné par l'outil de test : listé");
    }

    private static void ShieldBlocks()
    {
        Check.True(!GuesserRules.ShieldBlocks(targetIsShielded: true, guessesIgnoreShield: true), "Bouclier ignoré (défaut)");
        Check.True(GuesserRules.ShieldBlocks(targetIsShielded: true, guessesIgnoreShield: false), "Bouclier respecté");
        Check.True(!GuesserRules.ShieldBlocks(targetIsShielded: false, guessesIgnoreShield: false), "Cible sans bouclier");
    }

    private static void Scroll()
    {
        Check.Equal(0, ScrollListRules.MaxScroll(0), "Aucun rôle");
        Check.Equal(0, ScrollListRules.MaxScroll(15), "15 rôles : tout tient, pas de défilement");
        Check.Equal(1, ScrollListRules.MaxScroll(16), "16 rôles : une rangée de plus");
        Check.Equal(3, ScrollListRules.MaxScroll(24), "24 rôles : 8 rangées");

        Check.Equal(0f, ScrollListRules.Clamp(-2f, 24), "Pas plus haut que le haut");
        Check.Equal(3f, ScrollListRules.Clamp(9f, 24), "Pas plus bas que le bas");
        Check.Equal(1f, ScrollListRules.Settle(1.3f, speed: 0f, 24), "Arrêt sur la rangée la plus proche");
        Check.Equal(3f, ScrollListRules.Settle(1.3f, speed: 10f, 24), "Élan après un glissement rapide");

        Check.Equal(0f, ScrollListRules.Outside(index: 14, scroll: 0f), "Dernière rangée visible");
        Check.Equal(1f, ScrollListRules.Outside(index: 15, scroll: 0f), "Première rangée cachée, en bas");
        Check.Equal(1f, ScrollListRules.Outside(index: 0, scroll: 1f), "Rangée sortie par le haut");
        Check.Equal(1f, ScrollListRules.Opacity(0f), "Dans la fenêtre : pleine");
        Check.Equal(0f, ScrollListRules.Opacity(1f), "Sortie d'une rangée : retirée");

        // Chaque rôle est visible et cliquable à un arrêt au moins ; jamais plus de 15 à la fois.
        for (var total = 1; total <= 60; total++)
        {
            var seen = new HashSet<int>();
            for (var scroll = 0; scroll <= ScrollListRules.MaxScroll(total); scroll++)
            {
                var visible = 0;
                for (var index = 0; index < total; index++)
                {
                    if (ScrollListRules.Opacity(ScrollListRules.Outside(index, scroll)) <= 0f) continue;

                    visible++;
                    if (ScrollListRules.AcceptsClick(ScrollListRules.Outside(index, scroll), dragged: 0f)) seen.Add(index);
                }

                Check.True(visible <= 15, $"{total} rôles, rangée {scroll} : tient dans la fenêtre");
            }

            Check.Equal(total, seen.Count, $"{total} rôles : tous atteignables");
        }

        Check.Equal((0.5f, 0f), ScrollListRules.Thumb(scroll: 0f, count: 30), "Barre en haut, moitié de la hauteur pour 10 rangées");
        Check.Equal((0.5f, 0.5f), ScrollListRules.Thumb(scroll: 5f, count: 30), "Barre en bas");
        Check.Equal(0f, ScrollListRules.ScrollAt(0f, 30), "Barre tenue tout en haut");
        Check.Equal(5f, ScrollListRules.ScrollAt(1f, 30), "Barre tenue tout en bas");
        Check.Equal(2.5f, ScrollListRules.ScrollAt(0.5f, 30), "Barre tenue au milieu");
    }

    private static void ScrollIsNotAClick()
    {
        Check.True(ScrollListRules.AcceptsClick(outside: 0f, dragged: 0f), "Clic net");
        Check.True(ScrollListRules.AcceptsClick(0f, dragged: 0.1f), "Doigt qui tremble un peu");
        Check.True(!ScrollListRules.AcceptsClick(0f, dragged: 0.2f), "Glissé vers le haut");
        Check.True(!ScrollListRules.AcceptsClick(0f, dragged: -0.2f), "Glissé vers le bas");
        Check.True(!ScrollListRules.AcceptsClick(outside: 0.5f, dragged: 0f), "Case à moitié effacée");
    }

    private static void VoteIsReturned()
    {
        Check.True(GuesserRules.VoteIsReturned(votedFor: 4, dyingPlayer: 4), "Vote contre le mort");
        Check.True(!GuesserRules.VoteIsReturned(votedFor: 3, dyingPlayer: 4), "Vote contre un autre");
    }
}
