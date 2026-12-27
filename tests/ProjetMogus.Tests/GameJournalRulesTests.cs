using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using ProjetMogus.Journal;

namespace ProjetMogus.Tests;

/// <summary>Journal d'évènements d'une partie : chaque ligne doit rester du JSON lisible par un outil.</summary>
public static class GameJournalRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Journal de partie : une ligne porte l'heure, le nom de l'évènement puis ses champs, dans l'ordre", LineShape));
        tests.Add(("Journal de partie : pseudos avec guillemets, barres obliques et retours à la ligne restent du JSON", EscapesText));
        tests.Add(("Journal de partie : les nombres gardent le point même sur un PC en français, deux décimales au plus", NumbersAreInvariant));
        tests.Add(("Journal de partie : listes, objets imbriqués, valeur absente et énumération", NestedValues));
        tests.Add(("Journal de partie : position d'un joueur, états additionnés puis salle", Positions));
        tests.Add(("Journal de partie : boutons d'urgence restants, comptés par l'hôte", ButtonsLeft));
        tests.Add(("Journal de partie : une seule manche ouverte par réunion, même avec deux éjections", OpensRound));
        tests.Add(("Journal de partie : deux réglages de même titre gardent chacun leur clé", UniqueKeys));
        tests.Add(("Journal de partie : relevé de position sur une ligne, tampon réutilisé, JSON lisible", PositionsLines));
        tests.Add(("Journal de partie : début et fin d'un sabotage vus d'un relevé à l'autre", SabotageChanges));
        tests.Add(("Journal de partie : sabotage attribué à la demande qui vient d'arriver, sinon à personne", Saboteurs));
        tests.Add(("Journal de partie : une erreur de fichier arrête le journal, une autre seulement son évènement", FileErrors));
        tests.Add(("Journal de partie : nom de fichier daté, sans caractère interdit", FileNames));
        tests.Add(("Journal de partie : raison de fin du jeu, du mod, ou inconnue mais visible", ReasonNames));
        tests.Add(("Journal de partie : cible d'un vote, joueur ou valeur spéciale du jeu", VoteTargets));
        tests.Add(("Journal de partie : nom stable d'un rôle ou d'un modificateur", StableNames));
    }

    private static (string Key, object? Value)[] Fields(params (string Key, object? Value)[] fields) => fields;

    private static void LineShape()
    {
        var line = GameJournalRules.Line(12.5, "mort", Fields(("victime", (byte)4), ("cause", "Killed"), ("par", (byte)2)));
        Check.Equal("{\"t\":12.5,\"e\":\"mort\",\"victime\":4,\"cause\":\"Killed\",\"par\":2}", line, "Ligne d'une mort");
        Check.Equal("{\"t\":0,\"e\":\"manche\"}", GameJournalRules.Line(0, "manche", Fields()), "Évènement sans champ");
    }

    private static void EscapesText()
    {
        var name = "Le \"BG\" \\ de la\nstreet\t\u0001";
        var line = GameJournalRules.Line(1, "joueur", Fields(("nom", name)));
        using var parsed = JsonDocument.Parse(line);
        Check.Equal(name, parsed.RootElement.GetProperty("nom").GetString(), "Le pseudo relu est le pseudo écrit");
        Check.True(!line.Contains('\n') && !line.Contains('\r'), "Une ligne du journal tient sur une ligne");
    }

    private static void NumbersAreInvariant()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            var line = GameJournalRules.Line(3.14159, "x", Fields(("a", 1.5f), ("b", -0.004), ("c", 12), ("d", float.NaN), ("e", 2.0)));
            Check.Equal("{\"t\":3.14,\"e\":\"x\",\"a\":1.5,\"b\":0,\"c\":12,\"d\":null,\"e\":2}", line, "Point décimal, arrondi, pas de « moins zéro », nombre impossible");
            using var parsed = JsonDocument.Parse(line);
            Check.Equal(3.14, parsed.RootElement.GetProperty("t").GetDouble(), "Heure relue");
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    private static void NestedValues()
    {
        var line = GameJournalRules.Line(2, "partie", Fields(
            ("joueurs", new object[] { (byte)0, (byte)1 }),
            ("reglages", Fields(("delai", 22.5f), ("anonyme", true))),
            ("corps", null),
            ("mode", DayOfWeek.Monday),
            ("vide", Array.Empty<object>())));
        Check.Equal(
            "{\"t\":2,\"e\":\"partie\",\"joueurs\":[0,1],\"reglages\":{\"delai\":22.5,\"anonyme\":true},\"corps\":null,\"mode\":\"Monday\",\"vide\":[]}",
            line, "Liste, objet, absent, énumération, liste vide");
        using var parsed = JsonDocument.Parse(line);
        Check.Equal(2, parsed.RootElement.GetProperty("joueurs").GetArrayLength(), "Liste relue");
    }

    private static void Positions()
    {
        var alive = GameJournalRules.Position(3, 1.234f, -5.5f, dead: false, inVent: false, "Electrical", nearRoom: false);
        var ghostInVent = GameJournalRules.Position(7, 0f, 0f, dead: true, inVent: true, "Cafeteria", nearRoom: true);
        var nowhere = GameJournalRules.Position(1, 2f, 3f, dead: false, inVent: false, null, nearRoom: true);
        var line = GameJournalRules.Line(1, "mort", Fields(("positions", new object[] { alive, ghostInVent, nowhere })));
        Check.Equal(
            "{\"t\":1,\"e\":\"mort\",\"positions\":[[3,1.23,-5.5,0,\"Electrical\"],[7,0,0,7,\"Cafeteria\"],[1,2,3,0,null]]}",
            line, "Dans une salle, près d'une salle, carte sans salle");
        Check.Equal(GameJournalRules.FlagDead + GameJournalRules.FlagInVent + GameJournalRules.FlagNearRoom, (int)ghostInVent[3]!, "Mort, dans un évent, hors de toute salle");
    }

    private static void ButtonsLeft()
    {
        Check.Equal(0, GameJournalRules.ButtonsLeft(allowed: 1, used: 1), "Un bouton permis, un appel");
        Check.Equal(2, GameJournalRules.ButtonsLeft(allowed: 3, used: 1), "Trois permis, un appel");
        Check.Equal(0, GameJournalRules.ButtonsLeft(allowed: 1, used: 2), "Jamais négatif (appel forcé par le mod)");
    }

    private static void OpensRound()
    {
        Check.True(GameJournalRules.OpensRound(byIntro: true, meetingOpen: false, roundsSoFar: 0), "Fin de l'introduction : première manche");
        Check.True(!GameJournalRules.OpensRound(byIntro: true, meetingOpen: false, roundsSoFar: 1), "Introduction annoncée deux fois");
        Check.True(GameJournalRules.OpensRound(byIntro: false, meetingOpen: true, roundsSoFar: 1), "Après une réunion");
        Check.True(!GameJournalRules.OpensRound(byIntro: false, meetingOpen: false, roundsSoFar: 2), "Seconde éjection de la même réunion");
    }

    private static void PositionsLines()
    {
        var text = new StringBuilder("reste d'un relevé précédent");
        var players = new List<(byte Id, float X, float Y, int Flags)>
        {
            (0, 1.234f, -5.5f, GameJournalRules.Flags(dead: false, inVent: false)),
            (7, 0f, 12f, GameJournalRules.Flags(dead: true, inVent: true)),
        };
        GameJournalRules.PositionsLine(text, 12.5, players);
        Check.Equal("{\"t\":12.5,\"e\":\"p\",\"p\":[[0,1.23,-5.5,0],[7,0,12,3]]}", text.ToString(), "Deux joueurs");
        using var parsed = JsonDocument.Parse(text.ToString());
        Check.Equal(2, parsed.RootElement.GetProperty("p").GetArrayLength(), "Relevé relu");

        players.Clear();
        GameJournalRules.PositionsLine(text, 13, players);
        Check.Equal("{\"t\":13,\"e\":\"p\",\"p\":[]}", text.ToString(), "Personne sur la carte");
    }

    private static void SabotageChanges()
    {
        Check.Equal(GameJournalRules.SabotageChange.Started, GameJournalRules.ChangeOf(wasActive: false, isActive: true), "Commence");
        Check.Equal(GameJournalRules.SabotageChange.Ended, GameJournalRules.ChangeOf(wasActive: true, isActive: false), "Finit");
        Check.Equal(GameJournalRules.SabotageChange.None, GameJournalRules.ChangeOf(wasActive: true, isActive: true), "Dure");
        Check.Equal(GameJournalRules.SabotageChange.None, GameJournalRules.ChangeOf(wasActive: false, isActive: false), "Rien");
    }

    private static void Saboteurs()
    {
        Check.Equal<byte?>(4, GameJournalRules.Saboteur(4, 0.4), "Demande arrivée à l'instant");
        Check.Equal<byte?>(null, GameJournalRules.Saboteur(4, 20), "Demande trop ancienne : sabotage d'un autre (Farceur, jeu)");
        Check.Equal<byte?>(null, GameJournalRules.Saboteur(null, 0.1), "Aucune demande vue");
    }

    private static void FileErrors()
    {
        Check.True(GameJournalRules.IsFileError(new IOException("disque plein")), "Disque plein");
        Check.True(GameJournalRules.IsFileError(new ObjectDisposedException("fichier")), "Fichier déjà fermé");
        Check.True(GameJournalRules.IsFileError(new UnauthorizedAccessException()), "Accès refusé");
        Check.True(!GameJournalRules.IsFileError(new NullReferenceException()), "Objet du jeu disparu");
        Check.True(!GameJournalRules.IsFileError(new InvalidOperationException()), "Autre erreur");
    }

    private static void UniqueKeys()
    {
        var taken = new HashSet<string>();
        Check.Equal("Délai", GameJournalRules.UniqueKey("Délai", taken), "Premier");
        Check.Equal("Délai#2", GameJournalRules.UniqueKey("Délai", taken), "Deuxième");
        Check.Equal("Délai#3", GameJournalRules.UniqueKey("Délai", taken), "Troisième");
        Check.Equal("Portée", GameJournalRules.UniqueKey("Portée", taken), "Autre titre");
    }

    private static void FileNames()
    {
        var start = new DateTime(2026, 12, 26, 21, 44, 3);
        Check.Equal("2026-12-26_21-44-03_Polus.jsonl", GameJournalRules.FileName(start, "Polus"), "Carte simple");
        Check.Equal("2026-12-26_21-44-03_TheFungle.jsonl", GameJournalRules.FileName(start, "The Fungle"), "Espace retiré");
        Check.Equal("2026-12-26_21-44-03_map.jsonl", GameJournalRules.FileName(start, "../?*"), "Rien de gardable");
    }

    private static void ReasonNames()
    {
        var game = new Dictionary<int, string> { [0] = "CrewmatesByVote", [3] = "ImpostorsByKill" };
        var mod = new Dictionary<int, string> { [11] = "Lovers" };
        Check.Equal("ImpostorsByKill", GameJournalRules.ReasonName(3, game, mod), "Raison du jeu");
        Check.Equal("Lovers", GameJournalRules.ReasonName(11, game, mod), "Raison du mod");
        Check.Equal("Unknown(42)", GameJournalRules.ReasonName(42, game, mod), "Raison inconnue");
    }

    private static void VoteTargets()
    {
        Check.Equal("skip", (string)GameJournalRules.VoteTarget(253, 253, 255, 254, 252), "Vote blanc");
        Check.Equal("not_voted", (string)GameJournalRules.VoteTarget(255, 253, 255, 254, 252), "Pas voté");
        Check.Equal("missed", (string)GameJournalRules.VoteTarget(254, 253, 255, 254, 252), "Vote manqué");
        Check.Equal("dead", (string)GameJournalRules.VoteTarget(252, 253, 255, 254, 252), "Votant mort");
        Check.Equal<byte>(6, (byte)GameJournalRules.VoteTarget(6, 253, 255, 254, 252), "Vote contre le joueur 6");
    }

    private static void StableNames()
    {
        Check.Equal("Vulture", GameJournalRules.StableName("VultureRole"), "Rôle");
        Check.Equal("Bait", GameJournalRules.StableName("BaitModifier"), "Modificateur");
        Check.Equal("Role", GameJournalRules.StableName("Role"), "Pas de nom vide");
        Check.Equal("Crewmate", GameJournalRules.StableName("Crewmate"), "Rôle du jeu");
    }
}
