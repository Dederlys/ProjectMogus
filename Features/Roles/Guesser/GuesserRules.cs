using System;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>Issue d'une devinette.</summary>
public enum GuessOutcome
{
    /// <summary>Le rôle annoncé est le bon : la cible meurt.</summary>
    TargetDies,

    /// <summary>Le rôle annoncé est faux : c'est le Devin qui meurt.</summary>
    GuesserDies,
}

/// <summary>Sorte de Devin : le maléfique (imposteur), le gentil (équipier), ou aucun.</summary>
public enum GuesserKind
{
    None,
    Evil,
    Nice,
}

/// <summary>
/// Règles du Devin, d'après Better Other Roles (voir docs/regles-roles-bor.md) : en réunion, il
/// annonce le rôle d'un joueur. Juste, la cible meurt ; faux, c'est lui qui meurt.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class GuesserRules
{
    /// <summary>Juste : la cible meurt. Faux : le Devin meurt.</summary>
    public static GuessOutcome Resolve(int guessedRole, int actualRole) =>
        guessedRole == actualRole ? GuessOutcome.TargetDies : GuessOutcome.GuesserDies;

    /// <summary>
    /// Compteur de tirs quand le réglage est sur « ∞ » : les devinettes ne sont pas comptées
    /// (valeur ajoutée à la demande de l'utilisateur le 13 décembre 2026 : « le rôle limite
    /// naturellement le nombre de devinettes à la capacité du joueur à trouver les rôles »). Le
    /// défaut reste celui de Better Other Roles, 2 tirs : il l'a demandé le même jour.
    /// </summary>
    public const int Unlimited = -1;

    /// <summary>Tirs au début de la partie d'après le réglage : 0 (« ∞ ») veut dire sans limite.</summary>
    public static int StartingShots(int setting) => setting <= 0 ? Unlimited : setting;

    /// <summary>Tirs restants après une devinette : un de moins, sauf sans limite.</summary>
    public static int AfterShot(int shotsLeft) => shotsLeft == Unlimited ? Unlimited : shotsLeft > 0 ? shotsLeft - 1 : 0;

    /// <summary>Tirs restants en clair, pour le journal.</summary>
    public static string ShotsText(int shotsLeft) => shotsLeft == Unlimited ? "illimités" : shotsLeft.ToString();

    /// <summary>
    /// Vrai si le Devin peut tirer maintenant : il est vivant, il lui reste un tir (ou ses tirs
    /// ne sont pas limités), le vote est ouvert, et il n'a pas déjà tiré dans cette réunion (sauf
    /// réglage « plusieurs tirs »).
    /// </summary>
    public static bool CanShoot(bool guesserIsAlive, int shotsLeft, bool shotThisMeeting, bool multipleShots, bool votingOpen) =>
        guesserIsAlive && (shotsLeft > 0 || shotsLeft == Unlimited) && votingOpen && (multipleShots || !shotThisMeeting);

    /// <summary>
    /// Vrai si ce joueur peut être visé : un autre joueur, vivant, et pas un coéquipier que le
    /// réglage fait épargner.
    /// </summary>
    public static bool CanTarget(bool targetIsAlive, bool targetIsSelf, bool targetIsTeammate) =>
        targetIsAlive && !targetIsSelf && !targetIsTeammate;

    /// <summary>Sorte de Devin d'un joueur d'après son rôle ; le maléfique l'emporte (un joueur n'a qu'un rôle).</summary>
    public static GuesserKind KindOf(bool isEvilGuesser, bool isNiceGuesser) =>
        isEvilGuesser ? GuesserKind.Evil : isNiceGuesser ? GuesserKind.Nice : GuesserKind.None;

    /// <summary>Nom de la sorte de Devin, pour le journal.</summary>
    public static string Label(GuesserKind kind) => kind switch
    {
        GuesserKind.Evil => "Devin maléfique",
        GuesserKind.Nice => "Devin gentil",
        _ => "Devin",
    };

    /// <summary>Nombre de tirs de la partie pour cette sorte de Devin : chacune a son réglage et son compteur.</summary>
    public static int ShotsFor(GuesserKind kind, int evilShots, int niceShots) => kind switch
    {
        GuesserKind.Evil => evilShots,
        GuesserKind.Nice => niceShots,
        _ => 0,
    };

    /// <summary>
    /// Vrai si ce joueur peut être visé par cette sorte de Devin : vivant, pas lui-même. Le Devin
    /// gentil peut viser tout le monde, coéquipiers compris. Le Devin maléfique aussi, imposteurs
    /// compris, comme dans Better Other Roles (un bouton cible par joueur vivant, hors lui-même),
    /// sauf si l'hôte décoche « peut viser les imposteurs » : il épargne alors ses coéquipiers.
    /// Jusqu'au 13 décembre 2026 le mod les épargnait toujours, par choix de Claude ; l'utilisateur
    /// a demandé d'où venait la règle (« ce pourrait être utile pour les lovers ») et un réglage.
    /// </summary>
    public static bool CanTarget(GuesserKind kind, bool targetIsAlive, bool targetIsSelf, bool targetIsImpostor, bool evilCanGuessImpostors) =>
        kind != GuesserKind.None
        && CanTarget(targetIsAlive, targetIsSelf, kind == GuesserKind.Evil && targetIsImpostor && !evilCanGuessImpostors);

    /// <summary>
    /// Vrai si ce rôle figure dans la liste des rôles à deviner : jamais le propre rôle du
    /// Devin ni un rôle de fantôme ; toujours les rôles de base (équipier, imposteur) ; les
    /// autres seulement s'ils peuvent apparaître dans la partie (nombre et chance au-dessus
    /// de zéro) ou si l'outil de test les donne.
    /// </summary>
    public static bool IsListed(bool isOwnRole, bool isGhostRole, bool isBaseRole, int count, int chance, bool givenByTestTool)
    {
        if (isOwnRole || isGhostRole) return false;
        if (isBaseRole || givenByTestTool) return true;
        return count > 0 && chance > 0;
    }

    /// <summary>
    /// Vrai si le bouclier du Médecin arrête la devinette : la cible est protégée et le réglage
    /// « les devinettes ignorent le bouclier » est coupé. Aucun tir n'est alors consommé.
    /// </summary>
    public static bool ShieldBlocks(bool targetIsShielded, bool guessesIgnoreShield) =>
        targetIsShielded && !guessesIgnoreShield;

    /// <summary>Vrai si ce vote doit être rendu : il visait le joueur qui vient de mourir.</summary>
    public static bool VoteIsReturned(int votedFor, int dyingPlayer) => votedFor == dyingPlayer;

    public static string Explain(GuessOutcome outcome) => outcome switch
    {
        GuessOutcome.TargetDies => "le rôle annoncé est le bon : la cible meurt",
        _ => "le rôle annoncé est faux : le Devin meurt",
    };
}
