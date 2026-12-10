namespace ProjetMogus.Features.Roles.Vulture;

/// <summary>
/// Règles du Vautour, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il mange des
/// corps, qui disparaissent pour tout le monde, et gagne seul quand il en a mangé assez.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class VultureRules
{
    /// <summary>Vrai si le Vautour peut manger : un corps est à portée et il peut bouger.</summary>
    public static bool CanEat(bool bodyInRange, bool canMove) => bodyInRange && canMove;

    /// <summary>
    /// Vrai si ce corps est à portée du Vautour : dans le rayon, et sans mur entre eux (comme
    /// pour signaler un corps).
    /// </summary>
    public static bool InReach(float distance, float radius, bool wallBetween) => distance <= radius && !wallBetween;

    /// <summary>
    /// Vrai si le Vautour a gagné : il a mangé le nombre de corps demandé et il est vivant
    /// (le mod d'origine ne vérifie pas qu'il est vivant ; nous si).
    /// </summary>
    public static bool HasWon(int eaten, int needed, bool vultureIsAlive) => vultureIsAlive && needed > 0 && eaten >= needed;

    /// <summary>Corps qui restent à manger avant de gagner : le compteur du bouton « Manger ».</summary>
    public static int CorpsesLeft(int eaten, int needed) => eaten >= needed ? 0 : needed - eaten;

    /// <summary>Vrai si les flèches vers les corps s'affichent : réglage actif, chez le Vautour vivant, hors réunion.</summary>
    public static bool ShowsArrows(bool option, bool localIsVulture, bool localIsAlive, bool inMeeting) =>
        option && localIsVulture && localIsAlive && !inMeeting;

    /// <summary>Vrai si l'annonce de victoire reçue de l'hôte est valable : un seul gagnant, le Vautour.</summary>
    public static bool IsValidWin(int winnerCount, bool winnerIsVulture) => winnerCount == 1 && winnerIsVulture;
}
