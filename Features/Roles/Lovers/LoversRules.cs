using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>Destination d'un message écrit par le joueur local.</summary>
public enum LoversMessage
{
    /// <summary>Discussion ordinaire du jeu.</summary>
    Everyone,

    /// <summary>Discussion du couple.</summary>
    Couple,

    /// <summary>Message abandonné : il serait parti à tous en pleine manche.</summary>
    Dropped,
}

/// <summary>
/// Règles des Amoureux, d'après Better Other Roles (voir docs/regles-roles-bor.md) : un seul
/// couple par partie, tiré par l'hôte. Les deux se connaissent, peuvent mourir ensemble
/// (réglage), et gagnent seuls s'ils sont tous deux vivants quand il reste trois joueurs.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class LoversRules
{
    /// <summary>Nombre de joueurs vivants à partir duquel le couple vivant gagne seul.</summary>
    public const int WinAliveLimit = 3;

    /// <summary>Longueur maximale d'un message du couple, large pour une phrase de la discussion rapide.</summary>
    public const int MaxMessageLength = 200;

    /// <summary>
    /// Tirage du couple. Un premier tirage (1 à 100) contre la chance décide s'il y a un
    /// couple ; un second contre « chance qu'un amoureux soit imposteur » décide si le premier
    /// est pris parmi les imposteurs. Le second amoureux n'est jamais imposteur.
    /// </summary>
    /// <param name="crew">Joueurs possibles hors imposteurs (les neutres n'y sont pas).</param>
    /// <param name="impostors">Imposteurs.</param>
    /// <param name="couples">Nombre de couples réglé, 0 ou 1 ; à 0, jamais de couple.</param>
    /// <param name="chance">Chance qu'il y ait un couple, de 0 à 100.</param>
    /// <param name="impostorChance">Chance que le premier amoureux soit un imposteur, de 0 à 100.</param>
    /// <param name="forcedFirst">Premier amoureux imposé par l'outil de test (le couple existe alors toujours), ou nul.</param>
    /// <param name="roll">Tirage de 1 à 100.</param>
    /// <param name="pick">Tirage d'un indice entre 0 et le nombre donné, exclu.</param>
    public static (int First, int Second)? Draw(
        IReadOnlyList<int> crew,
        IReadOnlyList<int> impostors,
        int couples,
        int chance,
        int impostorChance,
        int? forcedFirst,
        Func<int> roll,
        Func<int, int> pick)
    {
        int first;
        if (forcedFirst.HasValue)
        {
            first = forcedFirst.Value;
        }
        else
        {
            if (couples <= 0 || roll() > chance) return null;

            if (impostors.Count > 0 && roll() <= impostorChance) first = Pick(impostors, pick);
            else if (crew.Count > 0) first = Pick(crew, pick);
            else return null;
        }

        var others = new List<int>();
        foreach (var player in crew)
        {
            if (player != first) others.Add(player);
        }

        if (others.Count == 0) return null;
        return (first, Pick(others, pick));
    }

    /// <summary>Partenaire de ce joueur dans le couple, ou nul s'il n'est pas amoureux.</summary>
    public static int? PartnerOf(int? first, int? second, int player)
    {
        if (!first.HasValue || !second.HasValue) return null;
        if (player == first.Value) return second;
        return player == second.Value ? first : null;
    }

    /// <summary>Vrai si le partenaire meurt aussi : réglage « les deux meurent » actif et partenaire encore vivant.</summary>
    public static bool PartnerDiesToo(bool bothDieOption, bool partnerIsAlive) => bothDieOption && partnerIsAlive;

    /// <summary>
    /// Vrai si le couple gagne seul : les deux sont vivants et il reste au plus trois joueurs
    /// vivants (donc même avec un troisième joueur innocent, comme dans le mod d'origine).
    /// </summary>
    public static bool WinAlone(bool bothAlive, int totalAlive) => bothAlive && totalAlive <= WinAliveLimit;

    /// <summary>
    /// Vrai si la victoire des imposteurs par le nombre est retenue : un amoureux est
    /// imposteur et le couple est vivant. La partie continue jusqu'à la victoire du couple
    /// ou la mort de l'un des deux.
    /// </summary>
    public static bool BlocksImpostorWin(bool winIsByNumbers, bool coupleHasImpostor, bool bothAlive) =>
        winIsByNumbers && coupleHasImpostor && bothAlive;

    /// <summary>Vrai si ce joueur voit les cœurs à côté des pseudos du couple : les deux amoureux et les fantômes.</summary>
    public static bool SeesHearts(bool viewerIsLover, bool viewerIsDead) => viewerIsLover || viewerIsDead;

    /// <summary>
    /// Vrai si la discussion du couple est ouverte à ce joueur : réglage actif, manche en cours
    /// (ni réunion ni élimination), et les deux amoureux vivants. Un mort n'y écrit pas : il
    /// pourrait dire à son partenaire qui l'a tué.
    /// </summary>
    public static bool ChatOpen(bool option, bool isLover, bool bothAlive, bool inRound) =>
        option && isLover && bothAlive && inRound;

    /// <summary>
    /// Où part un message écrit par le joueur local. Un amoureux vivant n'écrit jamais à tous
    /// pendant une manche, même si la discussion du couple vient de se fermer sous ses doigts.
    /// </summary>
    public static LoversMessage Route(bool chatOpen, bool isLover, bool isAlive, bool inRound)
    {
        if (chatOpen) return LoversMessage.Couple;
        return isLover && isAlive && inRound ? LoversMessage.Dropped : LoversMessage.Everyone;
    }

    /// <summary>
    /// Vrai si ce joueur lit un message du couple : les deux amoureux et les fantômes, comme
    /// dans Better Other Roles. Un joueur limité par le jeu à la discussion rapide ne reçoit pas
    /// de texte libre, sauf le sien.
    /// </summary>
    public static bool ReadsMessage(bool isSender, bool isLover, bool isDead, bool quickChatOnly, bool messageIsQuickChat)
    {
        if (isSender) return true;
        return (isLover || isDead) && (!quickChatOnly || messageIsQuickChat);
    }

    /// <summary>Texte d'un message du couple, sans balises de mise en forme (comme le fait le jeu), ou nul s'il est vide.</summary>
    public static string? CleanMessage(string? text)
    {
        var clean = Regex.Replace(text ?? string.Empty, "<.*?>", string.Empty).Trim();
        if (clean.Length > MaxMessageLength) clean = clean.Substring(0, MaxMessageLength);
        return clean.Length == 0 ? null : clean;
    }

    /// <summary>Vrai si l'annonce de victoire reçue de l'hôte est valable : deux gagnants, les deux amoureux.</summary>
    public static bool IsValidWin(int winnerCount, bool allWinnersAreLovers) => winnerCount == 2 && allWinnersAreLovers;

    private static int Pick(IReadOnlyList<int> players, Func<int, int> pick) =>
        players[Math.Clamp(pick(players.Count), 0, players.Count - 1)];
}
