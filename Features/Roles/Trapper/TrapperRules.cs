using System;

namespace ProjetMogus.Features.Roles.Trapper;

/// <summary>Ce que le Trappeur apprend des joueurs pris dans un piège révélé.</summary>
public enum TrapInfo
{
    /// <summary>Le rôle de chacun.</summary>
    Role,

    /// <summary>« Bon » (équipier) ou « mauvais » (imposteur ou neutre).</summary>
    GoodOrEvil,

    /// <summary>Le pseudo de chacun.</summary>
    Name,
}

/// <summary>
/// Règles du Trappeur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il pose des
/// pièges invisibles, qui notent les joueurs qui marchent dessus ; un piège assez déclenché est
/// révélé, et le Trappeur reçoit la liste à la réunion suivante.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class TrapperRules
{
    /// <summary>
    /// Rayon d'un piège, mesuré aux pieds du joueur : il faut marcher sur le dessin (0,9 de large,
    /// 0,54 de haut). Il valait 1, la portée de meurtre courte : en jeu, on était pris « beaucoup
    /// trop tôt » (retour de l'utilisateur, 7 décembre 2026).
    /// </summary>
    public const float Radius = 0.35f;

    /// <summary>Pièges disponibles au début de la partie.</summary>
    public const int InitialCharges = 1;

    /// <summary>Vrai si le Trappeur peut poser un piège : il lui en reste un, il peut bouger et n'est pas dans un évent.</summary>
    public static bool CanPlace(int charges, bool canMove, bool inVent) => charges > 0 && canMove && !inVent;

    /// <summary>
    /// Pièges disponibles après cette tâche finie : un de plus chaque fois que le nombre de
    /// tâches finies atteint un multiple du nombre réglé, sauf s'il est déjà au maximum (le
    /// piège gagné est alors perdu, comme dans le mod d'origine).
    /// </summary>
    public static int ChargesAfterTask(int charges, int max, int tasksDone, int tasksPerCharge)
    {
        if (tasksPerCharge <= 0 || tasksDone <= 0 || tasksDone % tasksPerCharge != 0) return charges;
        return charges < max ? charges + 1 : charges;
    }

    /// <summary>
    /// Vrai si le piège est armé : posé depuis le délai réglé, et le délai est écoulé aussi
    /// depuis la fin de la dernière réunion.
    /// </summary>
    public static bool IsArmed(float secondsSincePlaced, float secondsSinceMeetingEnd, float armDelay) =>
        secondsSincePlaced >= armDelay && secondsSinceMeetingEnd >= armDelay;

    /// <summary>
    /// Vrai si ce joueur déclenche le piège : piège armé et pas encore révélé, joueur vivant,
    /// hors évent, qui n'est pas le Trappeur, pas déjà noté par ce piège, et dans son rayon.
    /// </summary>
    public static bool Catches(bool armed, bool revealed, bool playerAlive, bool playerIsTrapper, bool playerInVent, bool alreadyCaught, float distance) =>
        armed && !revealed && playerAlive && !playerIsTrapper && !playerInVent && !alreadyCaught && distance <= Radius;

    /// <summary>Vrai si le piège est révélé : il a noté le nombre de joueurs réglé.</summary>
    public static bool IsRevealed(int caughtCount, int needed) => caughtCount >= Math.Max(1, needed);

    /// <summary>
    /// Opacité du piège pour ce spectateur, comme dans Better Other Roles (code relu le 9
    /// décembre 2026, choix de l'utilisateur) : le Trappeur et les fantômes le voient (à moitié
    /// tant qu'il n'est pas armé) ; un joueur que ce piège a pris le voit dès cet instant et
    /// jusqu'à son retrait ; les autres vivants ne le voient jamais, même une fois « révélé »
    /// (plein), ce qui veut seulement dire qu'il ne prend plus personne.
    /// </summary>
    public static float Opacity(bool viewerIsTrapper, bool viewerIsDead, bool armed, bool viewerWasCaught)
    {
        if (viewerWasCaught) return 1f;
        if (!viewerIsTrapper && !viewerIsDead) return 0f;
        return armed ? 1f : 0.5f;
    }

    /// <summary>Vrai si ce joueur compte comme « mauvais » dans la liste : imposteur ou neutre.</summary>
    public static bool IsEvil(bool isImpostor, bool isNeutral) => isImpostor || isNeutral;

    /// <summary>Vrai si le joueur pris reste retenu par le piège : durée de retenue réglée au-dessus de zéro.</summary>
    public static bool Holds(float holdSeconds) => holdSeconds > 0f;

    /// <summary>Vrai si la retenue continue : temps pas écoulé, joueur vivant, aucune réunion.</summary>
    public static bool HoldContinues(float secondsLeft, bool playerAlive, bool inMeeting) => secondsLeft > 0f && playerAlive && !inMeeting;
}
