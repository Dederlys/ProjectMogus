using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Lovers;

namespace ProjetMogus.Tests;

/// <summary>Amoureux : tirage du couple, partenaire, mort liée, victoire, cœurs.</summary>
public static class LoversRulesTests
{
    private static readonly int[] Crew = { 1, 2, 3, 4 };
    private static readonly int[] Impostors = { 7, 8 };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Amoureux : pas de couple à 0 %, toujours un couple à 100 %", DrawChance));
        tests.Add(("Amoureux : le premier peut être imposteur selon sa chance, le second jamais", DrawImpostor));
        tests.Add(("Amoureux : deux joueurs différents ; pas de couple s'il manque un second", DrawDistinct));
        tests.Add(("Amoureux : l'outil de test impose le premier amoureux, quelle que soit la chance", DrawForced));
        tests.Add(("Amoureux : chacun a l'autre pour partenaire, les autres joueurs personne", PartnerOf));
        tests.Add(("Amoureux : le partenaire meurt aussi seulement si le réglage le dit", PartnerDiesToo));
        tests.Add(("Amoureux : le couple vivant gagne seul à trois joueurs vivants ou moins", WinAlone));
        tests.Add(("Amoureux : la victoire des imposteurs par le nombre attend un couple vivant avec imposteur", BlocksImpostorWin));
        tests.Add(("Amoureux : cœurs vus par le couple et les fantômes ; victoire valable pour les deux amoureux", HeartsAndWin));
        tests.Add(("Amoureux : discussion du couple en manche, jamais envoyée à tous", Chat));
        tests.Add(("Amoureux : messages lus par le couple et les fantômes seulement, sans balises", ChatReaders));
        tests.Add(("Amoureux : animation de chagrin, vue par celui qui meurt, après l'élimination en cours", GriefWho));
        tests.Add(("Amoureux : chagrin en 3 s, entrée, pleurs, cœur fêlé puis brisé, chute sur le ventre, fondu", GriefTimeline));
        tests.Add(("Amoureux : les larmes tombent en s'écartant et s'effacent, seulement pendant les pleurs", GriefTears));
    }

    private static void GriefWho()
    {
        Check.True(GriefRules.Plays(dyingIsLocalPlayer: true), "Chez l'amoureux qui meurt");
        Check.True(!GriefRules.Plays(dyingIsLocalPlayer: false), "Pas chez les autres joueurs");
        Check.True(GriefRules.Waits(exileOnScreen: true), "Élimination à l'écran : on attend");
        Check.True(!GriefRules.Waits(exileOnScreen: false), "Sinon tout de suite");
        Check.True(!GriefRules.Done(2.99f) && GriefRules.Done(3f), "Finie au bout de 3 s");
    }

    private static void GriefTimeline()
    {
        Check.Near(3.0, GriefRules.Seconds, 0.0001, "Durée validée par l'utilisateur");

        var start = GriefRules.At(0f);
        Check.Near(0, start.Enter, 0.0001, "Début : hors écran");
        Check.True(!start.Crying && start.FallAngle == 0f && start.BubbleScale == 0f && start.BubbleAlpha == 0f, "Début : ni larmes, ni bulle, debout");
        Check.Near(1, start.Alpha, 0.0001, "Début : opaque");
        Check.True(GriefRules.Step(0f) == GriefStep.Enter, "Début : entrée");

        var crying = GriefRules.At(0.6f);
        Check.Near(1, crying.Enter, 0.0001, "0,6 s : en place");
        Check.True(crying.Crying && crying.Heart == GriefHeart.Whole, "0,6 s : il pleure, cœur entier");
        Check.True(crying.BubbleScale > 0f && crying.BubbleAlpha == 1f, "0,6 s : la bulle apparaît");
        Check.True(MathF.Abs(crying.Shake) <= 1f && crying.Sob >= 0f && crying.Sob <= 1f, "Sanglots bornés");
        Check.True(GriefRules.Step(0.6f) == GriefStep.Cry, "0,6 s : pleurs");

        Check.Near(1, GriefRules.At(0.75f).BubbleScale, 0.0001, "0,75 s : bulle à sa taille");
        Check.True(GriefRules.At(GriefRules.CrackAt + 0.01f).Heart == GriefHeart.Cracked, "Juste après 0,84 s : cœur fêlé");
        Check.Near(0, GriefRules.At(0.9f).HeartSplit, 0.0001, "Fêlé : moitiés encore jointes");

        var broken = GriefRules.At(1.3f);
        Check.True(broken.Heart == GriefHeart.Broken, "1,3 s : cœur brisé");
        Check.Near(1, broken.HeartSplit, 0.0001, "1,3 s : moitiés écartées");
        Check.Near(0, broken.FallAngle, 0.0001, "1,3 s : encore debout");
        Check.True(GriefRules.Step(1.3f) == GriefStep.Break, "1,3 s : cœur");

        var falling = GriefRules.At(1.92f);
        Check.True(!falling.Crying, "Pendant la chute : plus de larmes");
        Check.True(falling.FallAngle > 0f && falling.FallAngle < 90f, "1,92 s : en train de tomber");
        Check.True(GriefRules.At(1.8f).FallAngle < falling.FallAngle, "La chute avance");
        Check.Near(90, GriefRules.At(GriefRules.LandAt).FallAngle, 0.01, "2,16 s : à plat ventre");
        Check.True(GriefRules.At(2.28f).FallAngle < 90f, "Petit rebond après l'atterrissage");
        Check.Near(90, GriefRules.At(2.5f).FallAngle, 0.0001, "2,5 s : à plat, immobile");
        Check.Near(0, GriefRules.At(2.1f).BubbleAlpha, 0.0001, "La bulle a disparu avant l'atterrissage");
        Check.True(GriefRules.Step(2.3f) == GriefStep.Fall, "2,3 s : chute");

        Check.Near(1, GriefRules.At(2.7f).Alpha, 0.0001, "2,7 s : pas encore de fondu");
        Check.Near(0.5, GriefRules.At(2.85f).Alpha, 0.001, "2,85 s : à moitié effacé");
        Check.Near(0, GriefRules.At(3f).Alpha, 0.0001, "3 s : effacé");
        Check.Near(0, GriefRules.At(99f).Alpha, 0.0001, "Au-delà : reste effacé");
        Check.True(GriefRules.Step(2.9f) == GriefStep.Fade, "2,9 s : fondu");
    }

    private static void GriefTears()
    {
        Check.Near(0, GriefRules.Tear(0, 1f, crying: false).Alpha, 0.0001, "Hors des pleurs : invisible");

        var first = GriefRules.Tear(0, 0f, crying: true);
        Check.Near(1, first.Alpha, 0.0001, "Départ : opaque");
        Check.Near(0, first.Y, 0.0001, "Départ : à la hauteur de la visière");
        Check.True(first.X < 0f && GriefRules.Tear(1, 0.01f, true).X > 0f, "Une larme de chaque côté");

        var later = GriefRules.Tear(0, 0.26f, true);
        Check.True(later.Y < first.Y, "Elle tombe");
        Check.True(later.X < first.X, "Elle s'écarte");
        Check.Near(0.5, later.Alpha, 0.001, "À mi-chute : à moitié effacée");

        var again = GriefRules.Tear(0, GriefRules.TearSeconds + 0.01f, true);
        Check.True(again.Alpha > 0.9f, "Elle recommence au bout de sa chute");
        Check.True(MathF.Abs(GriefRules.Tear(2, 0f, true).Alpha - first.Alpha) > 0.1f, "Les larmes sont décalées dans le temps");
    }

    private static void Chat()
    {
        Check.True(LoversRules.ChatOpen(option: true, isLover: true, bothAlive: true, inRound: true), "Couple vivant, en manche");
        Check.True(!LoversRules.ChatOpen(option: false, isLover: true, bothAlive: true, inRound: true), "Réglage coupé");
        Check.True(!LoversRules.ChatOpen(option: true, isLover: false, bothAlive: true, inRound: true), "Un autre joueur");
        Check.True(!LoversRules.ChatOpen(option: true, isLover: true, bothAlive: false, inRound: true), "Un amoureux mort");
        Check.True(!LoversRules.ChatOpen(option: true, isLover: true, bothAlive: true, inRound: false), "En réunion : discussion du jeu");

        Check.Equal(LoversMessage.Couple, LoversRules.Route(chatOpen: true, isLover: true, isAlive: true, inRound: true), "En manche : au partenaire");
        Check.Equal(LoversMessage.Everyone, LoversRules.Route(chatOpen: false, isLover: true, isAlive: true, inRound: false), "Amoureux en réunion : à tous");
        Check.Equal(LoversMessage.Dropped, LoversRules.Route(chatOpen: false, isLover: true, isAlive: true, inRound: true), "Le partenaire vient de mourir : pas à tous");
        Check.Equal(LoversMessage.Everyone, LoversRules.Route(chatOpen: false, isLover: true, isAlive: false, inRound: true), "Amoureux fantôme : discussion des fantômes");
        Check.Equal(LoversMessage.Everyone, LoversRules.Route(chatOpen: false, isLover: false, isAlive: true, inRound: true), "Autre joueur : le jeu décide");
    }

    private static void ChatReaders()
    {
        Check.True(LoversRules.ReadsMessage(isSender: true, isLover: true, isDead: false, quickChatOnly: true, messageIsQuickChat: false), "Son propre message");
        Check.True(LoversRules.ReadsMessage(isSender: false, isLover: true, isDead: false, quickChatOnly: false, messageIsQuickChat: false), "Le partenaire");
        Check.True(LoversRules.ReadsMessage(isSender: false, isLover: false, isDead: true, quickChatOnly: false, messageIsQuickChat: false), "Un fantôme");
        Check.True(!LoversRules.ReadsMessage(isSender: false, isLover: false, isDead: false, quickChatOnly: false, messageIsQuickChat: true), "Un autre vivant : jamais");
        Check.True(!LoversRules.ReadsMessage(isSender: false, isLover: true, isDead: false, quickChatOnly: true, messageIsQuickChat: false), "Discussion rapide seule : pas de texte libre");
        Check.True(LoversRules.ReadsMessage(isSender: false, isLover: true, isDead: false, quickChatOnly: true, messageIsQuickChat: true), "Discussion rapide seule : phrase rapide");

        Check.Equal("salut", LoversRules.CleanMessage(" <size=90>salut</size> "), "Balises et espaces retirés");
        Check.Equal<string?>(null, LoversRules.CleanMessage("<b></b>  "), "Vide une fois nettoyé");
        Check.Equal<string?>(null, LoversRules.CleanMessage(null), "Rien");
        Check.Equal(LoversRules.MaxMessageLength, LoversRules.CleanMessage(new string('a', 500))!.Length, "Coupé à la longueur maximale");
    }

    private static void DrawChance()
    {
        Check.True(!LoversRules.Draw(Crew, Impostors, 1, chance: 0, impostorChance: 0, null, () => 1, _ => 0).HasValue, "0 % : jamais, même avec le plus petit tirage");
        Check.True(LoversRules.Draw(Crew, Impostors, 1, chance: 100, impostorChance: 0, null, () => 100, _ => 0).HasValue, "100 % : toujours, même avec le plus grand tirage");
        Check.True(LoversRules.Draw(Crew, Impostors, 1, chance: 50, impostorChance: 0, null, () => 50, _ => 0).HasValue, "50 % : tirage de 50, couple");
        Check.True(!LoversRules.Draw(Crew, Impostors, 1, chance: 50, impostorChance: 0, null, () => 51, _ => 0).HasValue, "50 % : tirage de 51, pas de couple");
        Check.True(!LoversRules.Draw(Crew, Impostors, couples: 0, chance: 100, impostorChance: 0, null, () => 1, _ => 0).HasValue, "0 couple réglé : jamais, même à 100 %");
    }

    private static void DrawImpostor()
    {
        var withImpostor = LoversRules.Draw(Crew, Impostors, 1, chance: 100, impostorChance: 100, null, () => 100, _ => 1);
        Check.Equal<(int, int)?>((8, 2), withImpostor, "Chance 100 % : premier parmi les imposteurs, second parmi les équipiers");

        var without = LoversRules.Draw(Crew, Impostors, 1, chance: 100, impostorChance: 0, null, () => 1, _ => 0);
        Check.Equal<(int, int)?>((1, 2), without, "Chance 0 % : deux équipiers");

        var noImpostors = LoversRules.Draw(Crew, Array.Empty<int>(), 1, chance: 100, impostorChance: 100, null, () => 1, _ => 0);
        Check.Equal<(int, int)?>((1, 2), noImpostors, "Aucun imposteur à prendre : deux équipiers");

        var dice = new Random(42);
        for (var draw = 0; draw < 300; draw++)
        {
            var couple = LoversRules.Draw(Crew, Impostors, 1, 100, 50, null, () => dice.Next(1, 101), count => dice.Next(count));
            Check.True(couple.HasValue, "Toujours un couple à 100 %");
            Check.True(Array.IndexOf(Impostors, couple!.Value.Second) < 0, "Le second amoureux n'est jamais imposteur");
            Check.True(couple.Value.First != couple.Value.Second, "Deux joueurs différents");
        }
    }

    private static void DrawDistinct()
    {
        Check.True(!LoversRules.Draw(new[] { 5 }, Array.Empty<int>(), 1, 100, 0, null, () => 1, _ => 0).HasValue, "Un seul équipier : pas de couple");
        Check.Equal<(int, int)?>((7, 5), LoversRules.Draw(new[] { 5 }, Impostors, 1, 100, 100, null, () => 1, _ => 0), "Un imposteur et le seul équipier");
        Check.True(!LoversRules.Draw(Array.Empty<int>(), Impostors, 1, 100, 0, null, () => 1, _ => 0).HasValue, "Aucun équipier : pas de couple");
    }

    private static void DrawForced()
    {
        Check.Equal<(int, int)?>((3, 1), LoversRules.Draw(Crew, Impostors, 1, chance: 0, impostorChance: 0, forcedFirst: 3, () => 100, _ => 0), "Hôte équipier imposé malgré 0 %");
        Check.Equal<(int, int)?>((7, 1), LoversRules.Draw(Crew, Impostors, 1, chance: 0, impostorChance: 0, forcedFirst: 7, () => 100, _ => 0), "Hôte imposteur imposé");
        Check.Equal<(int, int)?>((3, 1), LoversRules.Draw(Crew, Impostors, couples: 0, chance: 0, impostorChance: 0, forcedFirst: 3, () => 100, _ => 0), "Hôte imposé même avec 0 couple réglé");
    }

    private static void PartnerOf()
    {
        Check.Equal<int?>(4, LoversRules.PartnerOf(2, 4, player: 2), "Partenaire du premier");
        Check.Equal<int?>(2, LoversRules.PartnerOf(2, 4, player: 4), "Partenaire du second");
        Check.Equal<int?>(null, LoversRules.PartnerOf(2, 4, player: 3), "Un autre joueur");
        Check.Equal<int?>(null, LoversRules.PartnerOf(null, null, player: 0), "Pas de couple");
    }

    private static void PartnerDiesToo()
    {
        Check.True(LoversRules.PartnerDiesToo(bothDieOption: true, partnerIsAlive: true), "Réglage actif");
        Check.True(!LoversRules.PartnerDiesToo(bothDieOption: false, partnerIsAlive: true), "Réglage coupé (défaut)");
        Check.True(!LoversRules.PartnerDiesToo(bothDieOption: true, partnerIsAlive: false), "Partenaire déjà mort");
    }

    private static void WinAlone()
    {
        Check.True(LoversRules.WinAlone(bothAlive: true, totalAlive: 3), "Couple et un autre joueur");
        Check.True(LoversRules.WinAlone(bothAlive: true, totalAlive: 2), "Couple seul");
        Check.True(!LoversRules.WinAlone(bothAlive: true, totalAlive: 4), "Encore quatre vivants");
        Check.True(!LoversRules.WinAlone(bothAlive: false, totalAlive: 3), "Un amoureux mort");
    }

    private static void BlocksImpostorWin()
    {
        Check.True(LoversRules.BlocksImpostorWin(winIsByNumbers: true, coupleHasImpostor: true, bothAlive: true), "Imposteur amoureux vivant avec son partenaire");
        Check.True(!LoversRules.BlocksImpostorWin(winIsByNumbers: true, coupleHasImpostor: false, bothAlive: true), "Couple d'équipiers");
        Check.True(!LoversRules.BlocksImpostorWin(winIsByNumbers: true, coupleHasImpostor: true, bothAlive: false), "Un amoureux mort");
        Check.True(!LoversRules.BlocksImpostorWin(winIsByNumbers: false, coupleHasImpostor: true, bothAlive: true), "Autre fin de partie (sabotage)");
    }

    private static void HeartsAndWin()
    {
        Check.True(LoversRules.SeesHearts(viewerIsLover: true, viewerIsDead: false), "Un amoureux");
        Check.True(LoversRules.SeesHearts(viewerIsLover: false, viewerIsDead: true), "Un fantôme");
        Check.True(!LoversRules.SeesHearts(viewerIsLover: false, viewerIsDead: false), "Un autre joueur vivant");
        Check.True(LoversRules.IsValidWin(winnerCount: 2, allWinnersAreLovers: true), "Les deux amoureux");
        Check.True(!LoversRules.IsValidWin(winnerCount: 1, allWinnersAreLovers: true), "Un seul gagnant");
        Check.True(!LoversRules.IsValidWin(winnerCount: 2, allWinnersAreLovers: false), "Un gagnant qui n'est pas amoureux");
    }
}
