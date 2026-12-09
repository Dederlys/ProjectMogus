using System;
using System.Collections.Generic;
using ProjetMogus.Features.GameSummary;
using ProjetMogus.Features.MeetingInfo;

namespace ProjetMogus.Tests;

/// <summary>Résumé de fin de partie : cause de la mort, qui finit vivant, ordre et écriture des lignes.</summary>
public static class GameSummaryRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Résumé : un meurtre a un tueur ; un joueur qui se tue est un Shérif ou un Voleur qui s'est trompé ; une élimination est un vote", Causes));
        tests.Add(("Résumé : mort, parti ou brûlé par le Pyromane ne finit pas vivant ; la cause notée pendant la partie l'emporte", Final));
        tests.Add(("Résumé : vivants d'abord ; pseudo blanc si vivant, gris si mort ; rôle, modificateurs, cause, tâches entre parenthèses, séparés par des tirets", Lines));
        tests.Add(("Résumé : « Voleur → rôle volé », « rôle → Déchu », « Adjoint → Shérif » ; chaque rôle à sa couleur, flèche blanche", Roles));
    }

    private static void Causes()
    {
        Check.Equal(DeathCause.Killed, GameSummaryRules.FromMurder(killerIsVictim: false, victimIsSheriff: false, victimIsThief: false), "Meurtre ordinaire");
        Check.Equal(DeathCause.Killed, GameSummaryRules.FromMurder(false, victimIsSheriff: true, false), "Shérif tué par un autre : un meurtre");
        Check.Equal(DeathCause.WrongShot, GameSummaryRules.FromMurder(killerIsVictim: true, victimIsSheriff: true, false), "Shérif qui se tue : il a tiré sur un innocent");
        Check.Equal(DeathCause.FailedTheft, GameSummaryRules.FromMurder(killerIsVictim: true, false, victimIsThief: true), "Voleur qui se tue : il a visé un innocent");
        Check.Equal(DeathCause.Unknown, GameSummaryRules.FromMurder(killerIsVictim: true, false, false), "Autre mort sans tueur : inconnue");

        Check.Equal(DeathCause.Voted, GameSummaryRules.FromExile(killedByMod: false), "Élimination du jeu : un vote");
        Check.Equal(DeathCause.Unknown, GameSummaryRules.FromExile(killedByMod: true), "Mort en réunion provoquée par le mod, non expliquée d'avance");
    }

    private static void Final()
    {
        Check.True(GameSummaryRules.EndsAlive(isDead: false, disconnected: false, arsonistWon: false, isWinningArsonist: false), "Vivant");
        Check.True(!GameSummaryRules.EndsAlive(isDead: true, false, false, false), "Mort");
        Check.True(!GameSummaryRules.EndsAlive(false, disconnected: true, false, false), "Parti");
        Check.True(!GameSummaryRules.EndsAlive(false, false, arsonistWon: true, isWinningArsonist: false), "Brûlé avec les autres");
        Check.True(GameSummaryRules.EndsAlive(false, false, arsonistWon: true, isWinningArsonist: true), "Le Pyromane qui gagne reste vivant");

        Check.Equal((DeathCause?)null, GameSummaryRules.FinalCause(noted: null, isDead: false, disconnected: false, arsonistWon: false, isWinningArsonist: false), "Vivant : pas de cause");
        Check.Equal((DeathCause?)DeathCause.Guessed, GameSummaryRules.FinalCause(DeathCause.Guessed, true, false, true, false), "La cause notée l'emporte");
        Check.Equal((DeathCause?)DeathCause.Unknown, GameSummaryRules.FinalCause(null, isDead: true, false, false, false), "Mort sans cause notée");
        Check.Equal((DeathCause?)DeathCause.Exploded, GameSummaryRules.FinalCause(DeathCause.Exploded, isDead: true, false, false, false), "Tué par la bombe : la cause notée reste");
        Check.Equal((DeathCause?)DeathCause.Exploded, GameSummaryRules.FinalCause(DeathCause.Exploded, true, false, arsonistWon: true, false), "Tué par la bombe avant la victoire du Pyromane : pas brûlé");
        Check.Equal((DeathCause?)DeathCause.Disconnected, GameSummaryRules.FinalCause(null, false, disconnected: true, false, false), "Parti");
        Check.Equal((DeathCause?)DeathCause.Burned, GameSummaryRules.FinalCause(null, false, false, arsonistWon: true, isWinningArsonist: false), "Vivant quand le Pyromane gagne : brûlé");
        Check.Equal((DeathCause?)null, GameSummaryRules.FinalCause(null, false, false, arsonistWon: true, isWinningArsonist: true), "Le Pyromane lui-même");

        Check.True(GameSummaryRules.ShowsTasks(roleTasksCount: true, isThief: false, total: 8), "Équipier, même Shérif volé : tâches montrées");
        Check.True(GameSummaryRules.ShowsTasks(roleTasksCount: false, isThief: true, 8), "Voleur : vraies tâches, montrées même si elles ne comptent pas");
        Check.True(!GameSummaryRules.ShowsTasks(roleTasksCount: false, false, 8), "Imposteur ou autre neutre : tâches fausses, pas de compteur");
        Check.True(!GameSummaryRules.ShowsTasks(true, false, total: 0), "Aucune tâche (joueur de test)");
        Check.True(!GameSummaryRules.ShowsTasks(false, isThief: true, total: 0), "Voleur sans tâche");
    }

    private static List<RoleStep> One(string role, string hex) => new() { new RoleStep(role, hex) };

    private static void Roles()
    {
        var ninja = new RoleStep("Ninja", "FF1919");
        var sheriff = new RoleStep("Shérif", "F8CD46");
        var thief = new RoleStep("Voleur", "47632D");
        var deputy = new RoleStep("Adjoint", "F7DE80");
        var fallen = new RoleStep("Déchu", "808080");

        string Names(RoleStep role, bool wasThief, bool promoted, bool robbed)
        {
            var names = new List<string>();
            foreach (var step in GameSummaryRules.RoleSteps(role, thief, wasThief, deputy, promoted, fallen, robbed)) names.Add(step.Name);
            return string.Join(" → ", names);
        }

        Check.Equal("Ninja", Names(ninja, wasThief: false, promoted: false, robbed: false), "Joueur ordinaire");
        Check.Equal("Voleur → Ninja", Names(ninja, wasThief: true, promoted: false, robbed: false), "Ancien Voleur");
        Check.Equal("Ninja → Déchu", Names(ninja, wasThief: false, promoted: false, robbed: true), "Victime du Voleur");
        Check.Equal("Voleur → Ninja → Déchu", Names(ninja, wasThief: true, promoted: false, robbed: true), "Ancien Voleur volé à son tour");
        Check.Equal("Shérif", Names(sheriff, false, promoted: false, false), "Shérif depuis le début");
        Check.Equal("Adjoint → Shérif", Names(sheriff, false, promoted: true, false), "Adjoint promu");
        Check.Equal("Adjoint → Shérif → Déchu", Names(sheriff, false, promoted: true, robbed: true), "Adjoint promu, puis volé (partie du 7 décembre)");

        var none = new List<string>();
        var promotedLine = new SummaryLine("Bleu", Alive: true, GameSummaryRules.RoleSteps(sheriff, thief, false, deputy, true, fallen, false), none, (0, 10), null);
        Check.Equal(
            "<color=#FFFFFF>Bleu</color> - <color=#F7DE80>Adjoint</color><color=#FFFFFF> → </color><color=#F8CD46>Shérif</color> - <color=#FAD934>(0/10)</color>",
            GameSummaryRules.Rich(promotedLine),
            "Chaque rôle à sa couleur, flèche blanche");
        Check.Equal("Bleu (vivant) : Adjoint → Shérif, tâches 0/10", GameSummaryRules.Plain(promotedLine), "Journal : mêmes rôles, sans couleurs");

        var robbedLine = new SummaryLine("Rouge", Alive: false, GameSummaryRules.RoleSteps(ninja, thief, false, deputy, false, fallen, true), none, null, null);
        Check.True(
            GameSummaryRules.Rich(robbedLine).Contains("<color=#FF1919>Ninja</color><color=#FFFFFF> → </color><color=#808080>Déchu</color>"),
            "Victime du Voleur : son ancien rôle garde sa couleur, « Déchu » en gris");
    }

    private static void Lines()
    {
        var none = new List<string>();
        var dead = new SummaryLine("Bleu", Alive: false, One("Shérif", "F8CD46"), none, (3, 8), "tué par Rouge");
        var alive = new SummaryLine("Rouge", Alive: true, One("Ninja", "FF1919"), new List<string> { "Caméléon", "♥ Amoureux" }, null, null);
        var late = new SummaryLine("Vert", Alive: true, One("Équipier", "8CFFFF"), none, (8, 8), null);

        var ordered = GameSummaryRules.Order(new[] { dead, alive, late });
        Check.Equal("Rouge", ordered[0].Name, "Premier vivant, dans l'ordre des joueurs");
        Check.Equal("Vert", ordered[1].Name, "Second vivant");
        Check.Equal("Bleu", ordered[2].Name, "Les morts ensuite");

        Check.Equal("FFFFFF", GameSummaryRules.NameHex(alive: true), "Vivant : pseudo blanc");
        Check.Equal("8C8C8C", GameSummaryRules.NameHex(alive: false), "Mort : pseudo gris");

        Check.Equal(
            "<color=#8C8C8C>Bleu</color> - <color=#F8CD46>Shérif</color> - <color=#C8C8C8>tué par Rouge</color> - <color=#FAD934>(3/8)</color>",
            GameSummaryRules.Rich(dead),
            "Ligne d'un mort");
        Check.Equal(
            "<color=#FFFFFF>Rouge</color> - <color=#FF1919>Ninja</color> <color=#C8C8C8>(Caméléon, ♥ Amoureux)</color>",
            GameSummaryRules.Rich(alive),
            "Ligne d'un vivant avec modificateurs, sans tâches");
        Check.Equal(
            "<color=#FFFFFF>Vert</color> - <color=#8CFFFF>Équipier</color> - <color=#FAD934>(8/8)</color>",
            GameSummaryRules.Rich(late),
            "Vivant avec tâches : pas de tiret en trop à la place de la cause");

        // Couleur telle que la donne le jeu (MeetingInfoRule.Hex, avec « # ») : bêta-test B1.10.
        var fromGame = dead with { Roles = One("Shérif", MeetingInfoRule.Hex(0xF8, 0xCD, 0x46)) };
        var rich = GameSummaryRules.Rich(fromGame);
        Check.True(rich.Contains("<color=#F8CD46>Shérif</color>"), "Couleur du rôle avec « # » : balise valide");
        Check.True(!rich.Contains("##"), "Jamais de « ## » dans les balises");

        Check.Equal("Bleu (mort) : Shérif, tâches 3/8, tué par Rouge", GameSummaryRules.Plain(dead), "Journal, mort");
        Check.Equal("Rouge (vivant) : Ninja (Caméléon, ♥ Amoureux)", GameSummaryRules.Plain(alive), "Journal, vivant");
    }
}
