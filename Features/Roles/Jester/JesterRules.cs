namespace ProjetMogus.Features.Roles.Jester;

/// <summary>
/// Règles du Bouffon qui se décident sans le jeu, d'après Better Other Roles (voir
/// docs/regles-roles-bor.md). Logique pure : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class JesterRules
{
    /// <summary>
    /// Vrai si le joueur peut appeler une réunion d'urgence : tout le monde, sauf le Bouffon
    /// quand son réglage le lui interdit.
    /// </summary>
    public static bool CanCallMeeting(bool isJester, bool jesterAllowed) => !isJester || jesterAllowed;

    /// <summary>
    /// Vrai si le joueur peut utiliser une console de tâche. Le Bouffon ne fait pas de tâches,
    /// comme un imposteur : il n'utilise que les consoles que le jeu ouvre aux imposteurs
    /// (réparation des sabotages).
    /// </summary>
    public static bool CanUseConsole(bool isJester, bool consoleAllowsImpostors) => !isJester || consoleAllowsImpostors;

    /// <summary>
    /// Rayon de vision. Le Bouffon avec la vision des imposteurs voit comme eux : le rayon
    /// maximal de la carte multiplié par le réglage « vision des imposteurs », lumières
    /// coupées ou non. Sinon on garde le rayon calculé par le jeu.
    /// </summary>
    public static float LightRadius(bool isJester, bool impostorVision, float gameRadius, float mapMaxRadius, float impostorLightMod) =>
        isJester && impostorVision ? mapMaxRadius * impostorLightMod : gameRadius;

    /// <summary>
    /// Tient à jour « ce joueur est le Bouffon, ou l'était de son vivant » à chaque rôle qu'il
    /// reçoit : il le devient en recevant le rôle, le reste en recevant un rôle de fantôme, et
    /// cesse de l'être en recevant tout autre rôle (nouvelle partie). Le jeu, lui, ne garde pas
    /// de façon fiable le rôle qu'un fantôme avait de son vivant pour un rôle de mod.
    /// </summary>
    public static bool IsOrWasJester(bool wasBefore, bool newRoleIsJester, bool newRoleIsGhost) =>
        newRoleIsJester || (wasBefore && newRoleIsGhost);

    /// <summary>
    /// Vrai si l'annonce de victoire du Bouffon est recevable : un seul gagnant, et ce gagnant
    /// est (ou était de son vivant) le Bouffon.
    /// </summary>
    public static bool IsValidWin(int winnerCount, bool winnerIsOrWasJester) => winnerCount == 1 && winnerIsOrWasJester;
}
