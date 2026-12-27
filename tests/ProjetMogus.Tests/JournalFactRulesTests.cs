using System;
using System.Collections.Generic;
using ProjetMogus.Journal;

namespace ProjetMogus.Tests;

/// <summary>Faits connus d'un seul joueur : où ils partent, en combien d'octets, et ce que l'hôte en relit.</summary>
public static class JournalFactRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Faits des joueurs : réglage décoché ou hors partie, rien ne part ; l'hôte écrit sans envoyer", Routes));
        tests.Add(("Faits des joueurs : chaque sorte de fait est relue comme elle a été envoyée", EveryKindRoundTrips));
        tests.Add(("Faits des joueurs : un à quatre octets pour les faits courants, rien de ce que l'hôte sait déjà", StaysSmall));
        tests.Add(("Faits des joueurs : seuls les champs de la sorte voyagent, les autres sont perdus exprès", OnlyDeclaredFieldsTravel));
        tests.Add(("Faits des joueurs : grand nombre, joueur 0 et « personne » relus sans erreur", NumbersAndTargets));
        tests.Add(("Faits des joueurs : message vide, sorte inconnue, coupé ou trop long : illisible, jamais d'erreur", UnreadableMessages));
        tests.Add(("Faits des joueurs : fenêtre inconnue envoyée avec sa classe, coupée à la longueur permise", UnknownWindowCarriesItsClass));
        tests.Add(("Faits des joueurs : noms écrits par l'hôte (sorte, fenêtre, rapport du Détective)", NamesWrittenByHost));
        tests.Add(("Faits des joueurs : réponse du Médium et réparations de l'Ingénieur tiennent dans un octet", PackedCodes));
        tests.Add(("Faits des joueurs : une rafale est arrêtée, puis l'envoi reprend quand le rythme retombe", BudgetStopsBursts));
        tests.Add(("Faits des joueurs : les numéros des sortes ne changent pas d'une version à l'autre", KindNumbersAreStable));
    }

    private static void Routes()
    {
        Check.Equal(FactRoute.ToHost, JournalFactRules.RouteOf(enabled: true, inGame: true, isHost: false), "Joueur en partie");
        Check.Equal(FactRoute.Direct, JournalFactRules.RouteOf(enabled: true, inGame: true, isHost: true), "Hôte en partie");
        Check.Equal(FactRoute.None, JournalFactRules.RouteOf(enabled: false, inGame: true, isHost: false), "Réglage décoché chez un joueur");
        Check.Equal(FactRoute.None, JournalFactRules.RouteOf(enabled: false, inGame: true, isHost: true), "Réglage décoché chez l'hôte");
        Check.Equal(FactRoute.None, JournalFactRules.RouteOf(enabled: true, inGame: false, isHost: true), "Salon ou écran de fin");
    }

    // Un fait rempli de tous ses champs, puis réduit à ceux que sa sorte porte.
    private static Fact Expected(FactKind kind, byte? target, byte code, uint number, string text)
    {
        var fields = JournalFactRules.FieldsOf(kind);
        return new Fact(
            kind,
            fields.HasFlag(FactFields.Target) ? target : null,
            fields.HasFlag(FactFields.Code) ? code : (byte)0,
            fields.HasFlag(FactFields.Number) ? number : 0,
            fields.HasFlag(FactFields.Text) ? text : string.Empty);
    }

    private static void EveryKindRoundTrips()
    {
        foreach (FactKind kind in Enum.GetValues(typeof(FactKind)))
        {
            if (kind == FactKind.Invalid) continue;

            var sent = new Fact(kind, 6, 3, 300, "UnknownGame");
            var read = JournalFactRules.Unpack(JournalFactRules.Pack(sent));
            Check.Equal(Expected(kind, 6, 3, 300, "UnknownGame"), read, $"Fait « {kind} »");
        }
    }

    private static void StaysSmall()
    {
        Check.Equal(1, JournalFactRules.Pack(new Fact(FactKind.Reporting)).Length, "« Je rapporte mes faits »");
        Check.Equal(1, JournalFactRules.Pack(new Fact(FactKind.CuffsTriggered)).Length, "Menottes déclenchées");
        Check.Equal(2, JournalFactRules.Pack(new Fact(FactKind.DoorsClosed, Code: 7)).Length, "Portes fermées");
        Check.Equal(2, JournalFactRules.Pack(new Fact(FactKind.TrackerTrack, 4)).Length, "Joueur suivi");
        Check.Equal(3, JournalFactRules.Pack(new Fact(FactKind.TaskOpened, Code: 12, Number: 5)).Length, "Tâche ouverte");
        Check.Equal(2, JournalFactRules.Pack(new Fact(FactKind.WindowOpened, Code: (byte)WindowKind.Vitals)).Length, "Signes vitaux ouverts");
        Check.Equal(2, JournalFactRules.Pack(new Fact(FactKind.WindowClosed, Code: (byte)WindowKind.Admin)).Length, "Table d'administration fermée");
        Check.Equal(3, JournalFactRules.Pack(new Fact(FactKind.DetectiveReport, 4, JournalFactRules.LearnedKiller)).Length, "Rapport du Détective");
        Check.Equal(4, JournalFactRules.Pack(new Fact(FactKind.GuesserGuess, 4, 1, 100)).Length, "Annonce du Devin, rôle du jeu");

        foreach (FactKind kind in Enum.GetValues(typeof(FactKind)))
        {
            // Rôle du mod (numéro sur deux octets) : six octets au plus, texte à part.
            var size = JournalFactRules.Pack(new Fact(kind, 14, 255, ushort.MaxValue)).Length;
            Check.True(size <= 6, $"« {kind} » tient en {size} octets");
        }
    }

    private static void OnlyDeclaredFieldsTravel()
    {
        var read = JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.MedicReport, 5, 9, 1234, "phrase traduite")));
        Check.Equal(new Fact(FactKind.MedicReport, 5), read, "Rapport du Médecin : la victime, rien d'autre");
        Check.Equal(string.Empty, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.DoorsClosed, Text: "Salle"))).Text, "Pas de texte pour des portes");
    }

    private static void NumbersAndTargets()
    {
        Check.Equal(uint.MaxValue, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.TaskOpened, Code: 1, Number: uint.MaxValue))).Number, "Plus grand nombre");
        Check.Equal<uint>(127, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.TaskOpened, Code: 1, Number: 127))).Number, "Dernier nombre sur un octet");
        Check.Equal<uint>(128, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.TaskOpened, Code: 1, Number: 128))).Number, "Premier nombre sur deux octets");
        Check.Equal<byte?>(0, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.NinjaMark, 0))).Target, "Joueur 0, qui n'est pas « personne »");
        Check.Equal<byte?>(null, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.MediumAsk))).Target, "Âme partie : personne");
    }

    private static void UnreadableMessages()
    {
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(Array.Empty<byte>()).Kind, "Message vide");
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(new byte[] { 0 }).Kind, "Sorte nulle");
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(new byte[] { 200, 1, 2 }).Kind, "Sorte inconnue (version plus récente)");
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(new byte[] { (byte)FactKind.NinjaStrike, 4 }).Kind, "Coupé avant le code");
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(new byte[] { (byte)FactKind.TaskOpened, 4, 0x80 }).Kind, "Coupé au milieu du nombre");
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(new byte[] { (byte)FactKind.Reporting, 1 }).Kind, "Octets en trop");
        Check.Equal(FactKind.Invalid, JournalFactRules.Unpack(new byte[] { (byte)FactKind.TaskOpened, 4, 0x80, 0x80, 0x80, 0x80, 0x80, 0x01 }).Kind, "Nombre sans fin");
    }

    private static void UnknownWindowCarriesItsClass()
    {
        var read = JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.WindowOpened, Code: (byte)WindowKind.Other, Text: "NewMapGame")));
        Check.Equal("NewMapGame", read.Text, "Classe de la fenêtre");
        Check.Equal("NewMapGame", JournalFactRules.WindowName(read.Code, read.Text), "Nom écrit par l'hôte");

        var longName = new string('x', JournalFactRules.MaxText + 40);
        Check.Equal(JournalFactRules.MaxText, JournalFactRules.Unpack(JournalFactRules.Pack(new Fact(FactKind.WindowOpened, Text: longName))).Text.Length, "Classe trop longue");
    }

    private static void NamesWrittenByHost()
    {
        Check.Equal("task_opened", JournalFactRules.Snake(FactKind.TaskOpened.ToString()), "Sorte de fait");
        Check.Equal("reporting", JournalFactRules.Snake(FactKind.Reporting.ToString()), "Un seul mot");
        Check.Equal("door_log", JournalFactRules.WindowName((byte)WindowKind.DoorLog, null), "Capteurs de MIRA HQ");
        Check.Equal("admin", JournalFactRules.WindowName((byte)WindowKind.Admin, null), "Table d'administration");
        Check.Equal("other", JournalFactRules.WindowName((byte)WindowKind.Other, null), "Fenêtre inconnue sans classe");
        Check.Equal("other", JournalFactRules.WindowName(99, string.Empty), "Code inconnu");

        Check.Equal(WindowKind.Vitals, JournalFactRules.WindowKindOf("VitalsMinigame"), "Signes vitaux");
        Check.Equal(WindowKind.Cameras, JournalFactRules.WindowKindOf("PlanetSurveillanceMinigame"), "Caméras de Polus");
        Check.Equal(WindowKind.Door, JournalFactRules.WindowKindOf("DoorCardSwipeGame"), "Porte");
        Check.Equal(WindowKind.Other, JournalFactRules.WindowKindOf("SomethingNew"), "Classe inconnue");
        Check.Equal(WindowKind.Other, JournalFactRules.WindowKindOf(null), "Pas de classe");

        Check.Equal("killer", JournalFactRules.LearnedName(JournalFactRules.LearnedKiller), "Nom du tueur");
        Check.Equal("color_light", JournalFactRules.LearnedName(JournalFactRules.LearnedLightColor), "Couleur claire");
        Check.Equal("color_dark", JournalFactRules.LearnedName(JournalFactRules.LearnedDarkColor), "Couleur sombre");
        Check.Equal("nothing", JournalFactRules.LearnedName(JournalFactRules.LearnedNothing), "Meurtre trop ancien");
    }

    private static void PackedCodes()
    {
        var code = JournalFactRules.MediumCode(hint: 3, extra: true);
        Check.Equal(3, JournalFactRules.MediumHintOf(code), "Indice");
        Check.True(JournalFactRules.MediumExtraOf(code), "Information en plus");
        Check.True(!JournalFactRules.MediumExtraOf(JournalFactRules.MediumCode(hint: 3, extra: false)), "Pas d'information en plus");
        Check.Equal(0, JournalFactRules.MediumHintOf(JournalFactRules.MediumCode(hint: 0, extra: true)), "Premier indice");

        byte mask = 0;
        mask = JournalFactRules.WithRepair(mask, 0);
        mask = JournalFactRules.WithRepair(mask, 4);
        mask = JournalFactRules.WithRepair(mask, 12);
        var repairs = JournalFactRules.RepairsOf(mask);
        Check.Equal(2, repairs.Count, "Deux sabotages réparés, un numéro hors limite ignoré");
        Check.Equal(0, repairs[0], "Premier sabotage");
        Check.Equal(4, repairs[1], "Second sabotage");
        Check.Equal(0, JournalFactRules.RepairsOf(0).Count, "Rien de réparé");
    }

    private static void BudgetStopsBursts()
    {
        var budget = new JournalFactRules.Budget();
        for (var sent = 0; sent < JournalFactRules.MaxFacts; sent++) Check.True(budget.Allows(1.0), $"Fait n° {sent + 1} de la fenêtre");

        Check.True(!budget.Allows(1.5), "Un de trop dans la même fenêtre");
        Check.True(!budget.Allows(1.0 + JournalFactRules.WindowSeconds - 0.1), "Toujours dans la fenêtre");
        Check.True(budget.Allows(1.0 + JournalFactRules.WindowSeconds), "Fenêtre passée : l'envoi reprend");

        budget.Reset();
        for (var sent = 0; sent < JournalFactRules.MaxFacts; sent++) Check.True(budget.Allows(50.0), "Nouvelle partie : compte reparti de zéro");
    }

    // Un numéro changé ferait lire un fait pour un autre entre deux versions du mod.
    private static void KindNumbersAreStable()
    {
        Check.Equal(1, (int)FactKind.Reporting, "Reporting");
        Check.Equal(2, (int)FactKind.DoorsClosed, "DoorsClosed");
        Check.Equal(3, (int)FactKind.TaskOpened, "TaskOpened");
        Check.Equal(6, (int)FactKind.WindowClosed, "WindowClosed");
        Check.Equal(12, (int)FactKind.DetectiveReport, "DetectiveReport");
        Check.Equal(19, (int)FactKind.GuesserGuess, "GuesserGuess");
        Check.Equal(22, (int)FactKind.CuffsTriggered, "CuffsTriggered");
        Check.Equal(1, (int)WindowKind.Admin, "Admin");
        Check.Equal(8, (int)WindowKind.SpawnChoice, "SpawnChoice");
    }
}
