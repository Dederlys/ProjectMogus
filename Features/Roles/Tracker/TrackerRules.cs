namespace ProjetMogus.Features.Roles.Tracker;

/// <summary>
/// Règles du Traqueur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il choisit
/// un joueur à suivre, et une flèche lui montre où ce joueur se trouvait à la dernière mise à
/// jour. En option, un second bouton lui montre un court moment où sont les corps.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class TrackerRules
{
    /// <summary>Vrai si le Traqueur peut choisir ce joueur : il ne suit encore personne, et vise un autre joueur vivant.</summary>
    public static bool CanTrack(bool alreadyTracking, bool targetIsAlive, bool targetIsSelf) =>
        !alreadyTracking && targetIsAlive && !targetIsSelf;

    /// <summary>Vrai si la flèche doit reprendre la position du joueur suivi : rien d'affiché encore, ou intervalle écoulé.</summary>
    public static bool NeedsUpdate(bool arrowShown, float sinceUpdate, float interval) =>
        !arrowShown || sinceUpdate >= interval;

    /// <summary>Vrai si la flèche s'affiche : chez le Traqueur vivant, hors réunion, quand il suit quelqu'un.</summary>
    public static bool ShowsArrow(bool localIsTracker, bool localIsAlive, bool inMeeting, bool hasTarget) =>
        localIsTracker && localIsAlive && !inMeeting && hasTarget;

    /// <summary>
    /// Vrai si le joueur suivi est oublié à la fin d'une réunion (le bouton redevient
    /// utilisable) : seulement si le réglage le dit.
    /// </summary>
    public static bool ForgetsAfterMeeting(bool resetOption, bool hasTarget) => resetOption && hasTarget;

    /// <summary>Vrai si le bouton des corps existe pour ce Traqueur (réglage).</summary>
    public static bool CanTrackCorpses(bool option, bool localIsAlive) => option && localIsAlive;
}
