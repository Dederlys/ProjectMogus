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

/// <summary>Comment les autres joueurs apprennent la mort de chagrin d'un amoureux après un vote.</summary>
public enum LoversFarewellKind
{
    /// <summary>Rien à montrer.</summary>
    None,

    /// <summary>Une seconde éjection, purement visuelle, celle du partenaire, après celle de l'éjecté.</summary>
    SecondEjection,

    /// <summary>
    /// Une ligne ajoutée au texte de l'éjection : sur The Airship, l'éjection finit par le choix
    /// du point d'apparition, qu'une seconde scène recouvrirait.
    /// </summary>
    LineOnFirstEjection,
}

/// <summary>Décision prise à un début de manche annoncé par MiraAPI, à la fin d'une éjection.</summary>
public enum LoversRoundStart
{
    /// <summary>Le laisser partir.</summary>
    Pass,

    /// <summary>L'annuler : il part déjà, ou partira à la fin de la seconde éjection.</summary>
    Hold,
}

/// <summary>Où en est la seconde éjection de la réunion.</summary>
public enum LoversFarewellPhase
{
    /// <summary>Aucune seconde éjection dans cette réunion.</summary>
    Idle,

    /// <summary>Prévue : elle attend la fin de la première éjection.</summary>
    Scheduled,

    /// <summary>À l'écran.</summary>
    Showing,
}

/// <summary>
/// Un seul début de manche par réunion, malgré deux éjections. MiraAPI annonce un début de manche
/// à la fin de chaque éjection ; on ne sait pas si son annonce de la première passe avant ou
/// après la mort de l'éjecté (donc avant ou après que la seconde éjection soit prévue). Les deux
/// ordres sont traités : on retient tout début de manche pendant que la seconde éjection attend,
/// et tout début de manche après le premier laissé passer. Si la seconde éjection échoue ou
/// disparaît sans finir, <see cref="End"/> dit de lancer soi-même le début de manche retenu.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public sealed class LoversRoundStarts
{
    /// <summary>Où en est la seconde éjection.</summary>
    public LoversFarewellPhase Phase { get; private set; }

    /// <summary>Vrai si un début de manche est déjà parti dans cette réunion.</summary>
    public bool Passed { get; private set; }

    /// <summary>Vrai si un début de manche a été retenu dans cette réunion.</summary>
    public bool Held { get; private set; }

    /// <summary>Vrai tant que la seconde éjection est prévue ou à l'écran.</summary>
    public bool Busy => Phase != LoversFarewellPhase.Idle;

    /// <summary>Début de réunion, ou de partie : tout repart de zéro.</summary>
    public void Reset()
    {
        Phase = LoversFarewellPhase.Idle;
        Passed = false;
        Held = false;
    }

    /// <summary>La seconde éjection est prévue, après la première.</summary>
    public void Schedule() => Phase = LoversFarewellPhase.Scheduled;

    /// <summary>La seconde éjection est à l'écran.</summary>
    public void Show() => Phase = LoversFarewellPhase.Showing;

    /// <summary>Un début de manche est annoncé (hors introduction) : le laisser partir ou l'annuler.</summary>
    public LoversRoundStart OnRoundStart()
    {
        if (Passed || Phase == LoversFarewellPhase.Scheduled)
        {
            Held = true;
            return LoversRoundStart.Hold;
        }

        Passed = true;
        return LoversRoundStart.Pass;
    }

    /// <summary>
    /// La seconde éjection est finie, ratée ou abandonnée. Rend vrai s'il faut lancer soi-même le
    /// début de manche : un a été retenu et aucun n'est parti ; il compte alors comme parti.
    /// </summary>
    public bool End()
    {
        Phase = LoversFarewellPhase.Idle;
        if (!Held || Passed) return false;

        Passed = true;
        return true;
    }
}

/// <summary>
/// Règles des Amoureux, d'après Better Other Roles (voir docs/regles-roles-bor.md) : un seul
/// couple par partie, tiré par l'hôte. Les deux se connaissent, peuvent mourir ensemble
/// (réglage). Un couple avec un imposteur gagne seul s'ils sont tous deux vivants quand il reste
/// trois joueurs ; un couple de deux équipiers gagne avec l'équipage.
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
    /// Comment montrer à tous la mort de chagrin du partenaire d'un amoureux éjecté (demande de
    /// l'utilisateur, 14 décembre 2026) : rien si le partenaire ne meurt pas ou si ce n'est pas un
    /// vote ; une ligne sur l'éjection elle-même sur The Airship, dont
    /// l'éjection finit par le choix du point d'apparition ; sinon une seconde éjection.
    /// </summary>
    /// <param name="partnerDiesToo">Le partenaire meurt avec l'éjecté (voir <see cref="PartnerDiesToo"/>).</param>
    /// <param name="byVote">L'amoureux mort est celui qu'on éjecte (pas une devinette en réunion).</param>
    /// <param name="mapPicksSpawn">La carte fait choisir le point d'apparition après l'éjection (The Airship).</param>
    public static LoversFarewellKind Farewell(bool partnerDiesToo, bool byVote, bool mapPicksSpawn)
    {
        if (!partnerDiesToo || !byVote) return LoversFarewellKind.None;
        return mapPicksSpawn ? LoversFarewellKind.LineOnFirstEjection : LoversFarewellKind.SecondEjection;
    }

    /// <summary>Texte d'éjection suivi de la ligne d'adieu, sur une nouvelle ligne et une seule fois.</summary>
    public static string WithFarewellLine(string? text, string line)
    {
        if (string.IsNullOrEmpty(text)) return line;
        return text.Contains(line, StringComparison.Ordinal) ? text : text + "\n" + line;
    }

    /// <summary>
    /// Vrai si le couple gagne seul : l'un des deux est imposteur, les deux sont vivants et il
    /// reste au plus trois joueurs vivants. Un couple de deux équipiers n'a pas de fin à lui :
    /// il gagne avec l'équipage, et la partie continue à trois vivants (demande de l'utilisateur,
    /// 19 décembre 2026 : l'imposteur restant pouvait encore gagner). Écart voulu avec Better
    /// Other Roles, qui arrête la partie à trois vivants pour tout couple et fait alors gagner
    /// l'équipage avec le couple d'équipiers.
    /// </summary>
    public static bool WinAlone(bool coupleHasImpostor, bool bothAlive, int totalAlive) =>
        coupleHasImpostor && bothAlive && totalAlive <= WinAliveLimit;

    /// <summary>
    /// Vrai si l'outil de test impose l'hôte comme amoureux : option cochée, et partie locale
    /// seulement. En ligne l'option est ignorée, comme les rôles forcés du même outil (séance du
    /// 19 décembre 2026 : restée cochée, elle aurait fait de l'hôte un amoureux à chaque partie).
    /// </summary>
    public static bool ForcesHost(bool hostIsLoverOption, bool localGame) => hostIsLoverOption && localGame;

    /// <summary>
    /// Vrai si la victoire des imposteurs par le nombre est retenue : un amoureux est
    /// imposteur et le couple est vivant. La partie continue jusqu'à la victoire du couple
    /// ou la mort de l'un des deux.
    /// </summary>
    public static bool BlocksImpostorWin(bool winIsByNumbers, bool coupleHasImpostor, bool bothAlive) =>
        winIsByNumbers && coupleHasImpostor && bothAlive;

    /// <summary>
    /// Vrai si les tâches du couple sortent du décompte de l'équipage : le couple compte un
    /// imposteur et les deux amoureux sont vivants et présents. Comme dans Better Other Roles
    /// (`TasksHandler.cs`, « Tasks do not count if a Crewmate has an alive killing Lover », et
    /// `EndGamePatch.cs`, `CheckAndEndGameForTaskWin`) : l'équipier amoureux gagne avec son
    /// partenaire et n'a aucun intérêt à finir ses tâches ; tant qu'elles comptaient, l'équipage
    /// ne pouvait plus gagner aux tâches (signalé par l'utilisateur le 26 décembre 2026). Dès que
    /// l'un des deux meurt ou part, elles recomptent.
    /// </summary>
    public static bool TasksLeaveCount(bool coupleExists, bool coupleHasImpostor, bool bothAlive) =>
        coupleExists && coupleHasImpostor && bothAlive;

    /// <summary>
    /// Total des tâches de l'équipage, une fois celles de l'amoureux sorties. S'il n'en reste
    /// aucune (tous les autres sont imposteurs ou neutres), le jeu déclarerait aussitôt l'équipage
    /// vainqueur, 0 faite sur 0 : on compte alors une tâche, jamais faite. Better Other Roles ne
    /// donne pas non plus de victoire aux tâches quand le total est nul.
    /// </summary>
    public static int CrewTaskTotal(int total, bool loverTasksLeft) =>
        loverTasksLeft && total <= 0 ? 1 : total;

    /// <summary>Vrai si ce joueur voit les cœurs à côté des pseudos du couple : les deux amoureux et les fantômes.</summary>
    public static bool SeesHearts(bool viewerIsLover, bool viewerIsDead) => viewerIsLover || viewerIsDead;

    /// <summary>
    /// Description du rôle à l'écran d'introduction, suivie de la ligne qui nomme le partenaire :
    /// sur une nouvelle ligne, comme dans Better Other Roles, et une seule fois même si on repasse.
    /// </summary>
    /// <param name="blurb">Description écrite par le jeu, vide ou nulle si le rôle n'en a pas.</param>
    /// <param name="line">Ligne de l'amoureux, déjà mise en couleur.</param>
    public static string WithIntroLine(string? blurb, string line)
    {
        if (string.IsNullOrEmpty(blurb)) return line;
        return blurb.Contains(line, StringComparison.Ordinal) ? blurb : blurb + "\n" + line;
    }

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
