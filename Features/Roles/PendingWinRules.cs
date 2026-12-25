namespace ProjetMogus.Features.Roles;

/// <summary>
/// Victoire d'un rôle neutre que tous les joueurs constatent mais que l'hôte seul annonce
/// (Vautour, Bouffon, Pyromane) : quand l'hôte tombe à cet instant, le joueur devenu hôte
/// l'annonce à sa place. Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class PendingWinRules
{
    /// <summary>Secondes laissées à l'hôte du moment pour annoncer lui-même la fin de partie.</summary>
    public const float GraceSeconds = 3f;

    /// <summary>
    /// Au-delà, la victoire constatée est oubliée : un changement d'hôte bien plus tard ne doit
    /// pas terminer une partie que l'hôte d'alors avait choisi de laisser continuer.
    /// </summary>
    public const float MaxAgeSeconds = 30f;

    /// <summary>Vrai si la victoire constatée il y a tant de secondes est trop ancienne pour être reprise.</summary>
    public static bool Expired(float secondsSinceNoted) => secondsSinceNoted > MaxAgeSeconds;

    /// <summary>
    /// Vrai si ce jeu doit annoncer la victoire : il est l'hôte, ne l'a pas déjà annoncée, la
    /// partie est toujours en cours après le temps laissé à l'hôte d'alors, et la victoire n'est
    /// pas trop ancienne.
    /// </summary>
    public static bool NewHostAnnounces(bool amHost, bool announcedHere, float secondsSinceNoted, bool gameRunning) =>
        amHost && !announcedHere && gameRunning && secondsSinceNoted >= GraceSeconds && !Expired(secondsSinceNoted);
}
