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
        tests.Add(("Amoureux : seul le couple vivant qui compte un imposteur gagne seul à trois joueurs vivants ou moins", WinAlone));
        tests.Add(("Amoureux : « L'hôte est amoureux » ne joue qu'en partie locale", ForcesHost));
        tests.Add(("Amoureux : après un vote, seconde éjection du partenaire, ou une ligne sur The Airship", Farewell));
        tests.Add(("Amoureux : ligne d'adieu sous le texte d'éjection, une seule fois", FarewellLine));
        tests.Add(("Amoureux : un seul début de manche par réunion, annonce de MiraAPI avant la mort de l'éjecté", RoundStartsBeforeDeath));
        tests.Add(("Amoureux : un seul début de manche par réunion, annonce de MiraAPI après la mort de l'éjecté", RoundStartsAfterDeath));
        tests.Add(("Amoureux : seconde éjection ratée, le début de manche retenu repart une fois", RoundStartsFailure));
        tests.Add(("Amoureux : la victoire des imposteurs par le nombre attend un couple vivant avec imposteur", BlocksImpostorWin));
        tests.Add(("Amoureux : les tâches du couple vivant avec imposteur sortent du décompte, et recomptent à la mort de l'un", TasksLeaveCount));
        tests.Add(("Amoureux : tâches de l'amoureux sorties, un total nul ne fait pas gagner l'équipage", CrewTaskTotal));
        tests.Add(("Amoureux : cœurs vus par le couple et les fantômes ; victoire valable pour les deux amoureux", HeartsAndWin));
        tests.Add(("Amoureux : introduction, le nom du partenaire sous la description du rôle, une seule fois", IntroLine));
        tests.Add(("Amoureux : discussion du couple en manche, jamais envoyée à tous", Chat));
        tests.Add(("Amoureux : messages lus par le couple et les fantômes seulement, sans balises", ChatReaders));
        tests.Add(("Amoureux : animation de chagrin, vue par celui qui meurt, seulement en pleine manche", GriefWho));
        tests.Add(("Amoureux : personnage du chagrin à la taille des victimes du jeu, sinon à la taille mesurée", GriefSize));
        tests.Add(("Amoureux : chagrin en 3 s à 12 images par seconde, éclair, bande, pleurs, cœur fêlé puis brisé, chute sur le ventre", GriefTimeline));
        tests.Add(("Amoureux : les larmes tombent en s'écartant, par à-coups, seulement pendant les pleurs", GriefTears));
    }

    private static void IntroLine()
    {
        const string line = "♥ Amoureux de Test 4 ♥";
        Check.Equal("Protégez un joueur.\n" + line, LoversRules.WithIntroLine("Protégez un joueur.", line), "Sur une nouvelle ligne, après la description");
        Check.Equal("Protégez un joueur.\n" + line, LoversRules.WithIntroLine("Protégez un joueur.\n" + line, line), "Déjà écrite : pas de doublon");
        Check.Equal(line, LoversRules.WithIntroLine(string.Empty, line), "Rôle sans description : la ligne seule");
        Check.Equal(line, LoversRules.WithIntroLine(null, line), "Description absente : la ligne seule");
    }

    private static void GriefWho()
    {
        Check.True(GriefRules.Plays(dyingIsLocalPlayer: true, inRound: true), "Chez l'amoureux qui meurt, en pleine manche");
        Check.True(!GriefRules.Plays(dyingIsLocalPlayer: false, inRound: true), "Pas chez les autres joueurs");
        Check.True(!GriefRules.Plays(dyingIsLocalPlayer: true, inRound: false), "Pas en réunion ni après un vote : la seconde éjection ou la case barrée le montre");
        Check.True(!GriefRules.Done(2.99f) && GriefRules.Done(3f), "Finie au bout de 3 s");
    }

    private static void GriefSize()
    {
        Check.Near(1.89, GriefRules.CharacterHeight(modelHeight: 1.35f, gameVictimScale: 1.4f), 0.001, "Taille des victimes du jeu");
        Check.True(GriefRules.UsesGameScale(1.35f, 1.4f), "Échelle du jeu crédible : employée");
        Check.Near(GriefRules.MeasuredHeight, GriefRules.CharacterHeight(1.35f, 0f), 0.0001, "Échelle illisible : hauteur mesurée");
        Check.Near(GriefRules.MeasuredHeight, GriefRules.CharacterHeight(1.35f, 4f), 0.0001, "Échelle absurde (trop grand) : hauteur mesurée");
        Check.Near(GriefRules.MeasuredHeight, GriefRules.CharacterHeight(1.35f, 0.3f), 0.0001, "Échelle absurde (trop petit) : hauteur mesurée");
        Check.True(GriefRules.MeasuredHeight < 2.7f, "Plus petit que le premier dessin, jugé trop gros sur la bande du jeu");
    }

    private static void GriefTimeline()
    {
        Check.Near(3.0, GriefRules.Seconds, 0.0001, "Durée validée par l'utilisateur");
        Check.Equal(12, GriefRules.FramesPerSecond, "Douze images par seconde, comme les animations du jeu");
        Check.Equal(GriefRules.At(0.50f), GriefRules.At(0.58f), "Une pose est tenue un douzième de seconde");

        var start = GriefRules.At(0f);
        Check.True(start.Flash && start.BandScale == 0f && !start.Character, "Début : éclair blanc, ni bande ni personnage");
        Check.True(!start.Crying && start.FallAngle == 0f && start.BubbleScale == 0f, "Début : ni larmes, ni bulle");
        Check.True(GriefRules.Step(0f) == GriefStep.Enter, "Début : entrée");

        var first = GriefRules.At(1f / 12f);
        var second = GriefRules.At(2f / 12f);
        var open = GriefRules.At(3f / 12f);
        Check.True(!first.Flash, "L'éclair ne dure qu'une image");
        Check.True(first.BandScale > 0f && first.BandScale < second.BandScale && second.BandScale < 1f, "La bande s'ouvre en trois crans");
        Check.True(first.BandAngle > 0f && second.BandAngle < 0f, "Elle penche d'un côté puis de l'autre en s'ouvrant");
        Check.True(open.BandScale == 1f && open.BandAngle == 0f, "0,25 s : bande ouverte, droite");
        Check.True(!second.Character && open.Character, "Le personnage apparaît d'un coup, bande ouverte");
        Check.True(open.StretchX > 1f && open.StretchY < 1f, "Il apparaît écrasé");
        Check.True(GriefRules.At(4f / 12f).StretchY > 1f, "Puis étiré");

        var crying = GriefRules.At(0.6f);
        Check.True(crying.Crying && crying.Heart == GriefHeart.Whole, "0,6 s : il pleure, cœur entier");
        Check.True(crying.BubbleScale > 1f, "0,6 s : la bulle dépasse sa taille en apparaissant");
        Check.True(MathF.Abs(crying.Shake) == 1f, "Sanglots : tremblement franc");
        Check.True(GriefRules.At(0.5f).StretchY < 1f && GriefRules.At(0.67f).StretchY == 1f, "Sanglots : écrasé, puis au repos");
        Check.True(GriefRules.Step(0.6f) == GriefStep.Cry, "0,6 s : pleurs");

        Check.Near(1, GriefRules.At(0.75f).BubbleScale, 0.0001, "0,75 s : bulle à sa taille");
        Check.Near(0.8333, GriefRules.CrackAt, 0.001, "Fêlure à 0,83 s, sur le craquement du son");
        var cracked = GriefRules.At(GriefRules.CrackAt);
        Check.True(cracked.Heart == GriefHeart.Cracked && cracked.HeartPop > 1f, "Fêlure : le cœur grossit une image");
        Check.True(GriefRules.At(0.95f).Heart == GriefHeart.Cracked && GriefRules.At(0.95f).HeartPop == 1f, "Puis reprend sa taille, fêlé");
        Check.Near(0, GriefRules.At(0.95f).HeartSplit, 0.0001, "Fêlé : moitiés encore jointes");

        var broken = GriefRules.At(1.3f);
        Check.True(broken.Heart == GriefHeart.Broken, "1,3 s : cœur brisé");
        Check.Near(1, broken.HeartSplit, 0.0001, "1,3 s : moitiés écartées");
        Check.Near(0, broken.FallAngle, 0.0001, "1,3 s : encore debout");
        Check.True(GriefRules.Step(1.3f) == GriefStep.Break, "1,3 s : cœur");

        Check.True(GriefRules.At(1.7f).FallAngle < 0f, "1,7 s : recul avant la chute");
        var falling = GriefRules.At(1.95f);
        Check.True(!falling.Crying, "Pendant la chute : plus de larmes");
        Check.True(falling.FallAngle > 0f && falling.FallAngle < 90f, "1,95 s : en train de tomber");
        Check.True(GriefRules.At(1.85f).FallAngle < falling.FallAngle, "La chute avance");
        Check.Near(0, falling.BubbleScale, 0.0001, "La bulle a sauté au début de la chute");

        Check.Near(2.1667, GriefRules.LandAt, 0.001, "Atterrissage à 2,17 s, sur le choc du son");
        var landed = GriefRules.At(GriefRules.LandAt);
        Check.Near(90, landed.FallAngle, 0.01, "Atterrissage : à plat ventre");
        Check.True(landed.StretchX < 1f && landed.StretchY > 1f, "Atterrissage : écrasé contre le sol");
        Check.Near(1, GriefRules.At(2.27f).Lift, 0.0001, "Petit rebond après l'atterrissage");
        var still = GriefRules.At(2.5f);
        Check.True(still.FallAngle == 90f && still.Lift == 0f && still.StretchX == 1f, "2,5 s : à plat, immobile");
        Check.True(GriefRules.Step(2.3f) == GriefStep.Fall, "2,3 s : chute");

        Check.True(GriefRules.At(2.7f).Character && GriefRules.At(2.7f).BandScale == 1f, "2,7 s : encore là");
        var closing = GriefRules.At(2.78f);
        Check.True(!closing.Character && closing.BandScale < 1f && closing.BandScale > 0f, "2,78 s : le personnage a disparu, la bande se referme");
        Check.True(GriefRules.At(2.86f).BandScale < closing.BandScale, "Elle se referme en crans");
        Check.Near(0, GriefRules.At(2.95f).BandScale, 0.0001, "Dernière image : plus rien");
        Check.Near(0, GriefRules.At(99f).BandScale, 0.0001, "Au-delà : plus rien");
        Check.True(GriefRules.Step(2.9f) == GriefStep.Fade, "2,9 s : fermeture");
    }

    private static void GriefTears()
    {
        Check.Near(0, GriefRules.Tear(0, 1f, crying: false).Alpha, 0.0001, "Hors des pleurs : invisible");

        var first = GriefRules.Tear(0, 0f, crying: true);
        Check.Near(1, first.Alpha, 0.0001, "Départ : visible");
        Check.Near(0, first.Y, 0.0001, "Départ : à la hauteur de la visière");
        Check.True(first.X < 0f && GriefRules.Tear(1, 0.01f, true).X > 0f, "Une larme de chaque côté");

        var later = GriefRules.Tear(0, 0.26f, true);
        Check.True(later.Y < first.Y, "Elle tombe");
        Check.True(later.X < first.X, "Elle s'écarte");
        Check.Near(1, later.Alpha, 0.0001, "À mi-chute : toujours visible, pas de fondu");
        Check.Equal(GriefRules.Tear(0, 0.26f, true), GriefRules.Tear(0, 0.32f, true), "Elle avance par douzièmes de seconde");
        Check.Near(0, GriefRules.Tear(0, 0.45f, true).Alpha, 0.0001, "Au bout de sa course : disparue d'un coup");

        var again = GriefRules.Tear(0, GriefRules.TearSeconds + 0.07f, true);
        Check.True(again.Alpha == 1f && again.Y > later.Y, "Elle recommence en haut");
        Check.True(GriefRules.Tear(2, 0f, true).Y < first.Y, "Les larmes sont décalées dans le temps");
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

    private static void Farewell()
    {
        Check.Equal(LoversFarewellKind.SecondEjection, LoversRules.Farewell(partnerDiesToo: true, byVote: true, mapPicksSpawn: false), "Vote, partenaire mort de chagrin : seconde éjection");
        Check.Equal(LoversFarewellKind.LineOnFirstEjection, LoversRules.Farewell(partnerDiesToo: true, byVote: true, mapPicksSpawn: true), "The Airship : une ligne sur l'éjection");
        Check.Equal(LoversFarewellKind.None, LoversRules.Farewell(partnerDiesToo: false, byVote: true, mapPicksSpawn: false), "Le partenaire ne meurt pas");
        Check.Equal(LoversFarewellKind.None, LoversRules.Farewell(partnerDiesToo: true, byVote: false, mapPicksSpawn: false), "Pas un vote (devinette en réunion)");
        Check.Equal(LoversFarewellKind.None, LoversRules.Farewell(partnerDiesToo: true, byVote: false, mapPicksSpawn: true), "Pas un vote, même sur The Airship");
    }

    private static void FarewellLine()
    {
        const string line = "Test 2 n'a pas supporté de perdre Test 1.";
        Check.Equal("Test 1 a été éjecté.\n" + line, LoversRules.WithFarewellLine("Test 1 a été éjecté.", line), "Sur une nouvelle ligne");
        Check.Equal("Test 1 a été éjecté.\n" + line, LoversRules.WithFarewellLine("Test 1 a été éjecté.\n" + line, line), "Déjà écrite : pas de doublon");
        Check.Equal(line, LoversRules.WithFarewellLine(null, line), "Texte absent : la ligne seule");
    }

    // MiraAPI annonce la fin de la première éjection avant que l'éjecté meure : elle part, la seconde est retenue.
    private static void RoundStartsBeforeDeath()
    {
        var starts = new LoversRoundStarts();
        starts.Reset();
        Check.True(!starts.Busy, "Début de réunion : rien de prévu");
        Check.Equal(LoversRoundStart.Pass, starts.OnRoundStart(), "Fin de la première éjection : part");
        starts.Schedule();
        Check.True(starts.Busy, "Seconde éjection prévue");
        starts.Show();
        Check.True(starts.Busy, "Seconde éjection à l'écran");
        Check.Equal(LoversRoundStart.Hold, starts.OnRoundStart(), "Fin de la seconde : déjà parti, retenu");
        Check.True(!starts.End(), "Rien à relancer");
        Check.True(!starts.Busy, "Fini");
    }

    // MiraAPI annonce la fin de la première éjection après la mort de l'éjecté : elle est retenue, la seconde part.
    private static void RoundStartsAfterDeath()
    {
        var starts = new LoversRoundStarts();
        starts.Schedule();
        Check.Equal(LoversRoundStart.Hold, starts.OnRoundStart(), "Fin de la première éjection : retenu, la seconde suit");
        starts.Show();
        Check.Equal(LoversRoundStart.Pass, starts.OnRoundStart(), "Fin de la seconde : part");
        Check.Equal(LoversRoundStart.Hold, starts.OnRoundStart(), "Une troisième annonce : retenue");
        Check.True(!starts.End(), "Rien à relancer");

        starts.Reset();
        Check.True(!starts.Passed && !starts.Held && !starts.Busy, "Réunion suivante : remis à zéro");
        Check.Equal(LoversRoundStart.Pass, starts.OnRoundStart(), "Réunion sans seconde éjection : part");
    }

    private static void RoundStartsFailure()
    {
        var starts = new LoversRoundStarts();
        starts.Schedule();
        Check.Equal(LoversRoundStart.Hold, starts.OnRoundStart(), "Fin de la première éjection : retenu");
        Check.True(starts.End(), "Seconde éjection ratée : relancer le début de manche retenu");
        Check.True(!starts.Busy && starts.Passed, "Il compte comme parti");
        Check.True(!starts.End(), "Une seule fois");
        Check.Equal(LoversRoundStart.Hold, starts.OnRoundStart(), "Une annonce tardive : retenue");

        var vanished = new LoversRoundStarts();
        vanished.Schedule();
        vanished.Show();
        Check.True(!vanished.End(), "Scène disparue sans rien retenir (annonce d'avant déjà partie ou jamais venue) : rien à relancer");
    }

    private static void WinAlone()
    {
        Check.True(LoversRules.WinAlone(coupleHasImpostor: true, bothAlive: true, totalAlive: 3), "Couple avec imposteur et un autre joueur");
        Check.True(LoversRules.WinAlone(coupleHasImpostor: true, bothAlive: true, totalAlive: 2), "Couple avec imposteur, seul");
        Check.True(!LoversRules.WinAlone(coupleHasImpostor: true, bothAlive: true, totalAlive: 4), "Encore quatre vivants");
        Check.True(!LoversRules.WinAlone(coupleHasImpostor: true, bothAlive: false, totalAlive: 3), "Un amoureux mort");

        // Séance du 19 décembre 2026 : deux équipiers amoureux et un imposteur, la partie s'arrêtait à tort.
        Check.True(!LoversRules.WinAlone(coupleHasImpostor: false, bothAlive: true, totalAlive: 3), "Deux équipiers amoureux et un troisième joueur : la partie continue");
        Check.True(!LoversRules.WinAlone(coupleHasImpostor: false, bothAlive: true, totalAlive: 2), "Deux équipiers amoureux seuls : c'est l'équipage qui gagne, par le jeu");
    }

    private static void ForcesHost()
    {
        Check.True(LoversRules.ForcesHost(hostIsLoverOption: true, localGame: true), "Outil de test, partie locale : l'hôte est amoureux");
        Check.True(!LoversRules.ForcesHost(hostIsLoverOption: true, localGame: false), "Option restée cochée en ligne : ignorée");
        Check.True(!LoversRules.ForcesHost(hostIsLoverOption: false, localGame: true), "Option décochée");
    }

    private static void BlocksImpostorWin()
    {
        Check.True(LoversRules.BlocksImpostorWin(winIsByNumbers: true, coupleHasImpostor: true, bothAlive: true), "Imposteur amoureux vivant avec son partenaire");
        Check.True(!LoversRules.BlocksImpostorWin(winIsByNumbers: true, coupleHasImpostor: false, bothAlive: true), "Couple d'équipiers");
        Check.True(!LoversRules.BlocksImpostorWin(winIsByNumbers: true, coupleHasImpostor: true, bothAlive: false), "Un amoureux mort");
        Check.True(!LoversRules.BlocksImpostorWin(winIsByNumbers: false, coupleHasImpostor: true, bothAlive: true), "Autre fin de partie (sabotage)");
    }

    private static void TasksLeaveCount()
    {
        // Signalé le 26 décembre 2026 : Morphling amoureux d'une Traqueuse à 4 tâches sur 11, tous
        // les autres équipiers à 11 sur 11, et la partie ne finissait pas.
        Check.True(LoversRules.TasksLeaveCount(coupleExists: true, coupleHasImpostor: true, bothAlive: true), "Imposteur amoureux vivant avec son partenaire : hors décompte");
        Check.True(!LoversRules.TasksLeaveCount(coupleExists: true, coupleHasImpostor: true, bothAlive: false), "Un des deux est mort ou parti : les tâches recomptent");
        Check.True(!LoversRules.TasksLeaveCount(coupleExists: true, coupleHasImpostor: false, bothAlive: true), "Deux équipiers amoureux : leurs tâches comptent");
        Check.True(!LoversRules.TasksLeaveCount(coupleExists: false, coupleHasImpostor: true, bothAlive: true), "Pas de couple");
    }

    private static void CrewTaskTotal()
    {
        Check.Equal(1, LoversRules.CrewTaskTotal(total: 0, loverTasksLeft: true), "Plus aucune tâche à compter : une tâche jamais faite, pas de victoire 0 sur 0");
        Check.Equal(22, LoversRules.CrewTaskTotal(total: 22, loverTasksLeft: true), "Il reste des tâches : total inchangé");
        Check.Equal(0, LoversRules.CrewTaskTotal(total: 0, loverTasksLeft: false), "Total nul sans amoureux sorti : laissé au jeu");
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
