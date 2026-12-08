namespace ProjetMogus.Features.Tasks;

/// <summary>
/// Limite du jeu sur la tâche « Scan » : quand les tâches visuelles sont désactivées, le jeu
/// retire le scan de la liste dès que trois ont été distribués dans la partie, tous joueurs
/// confondus. Il sert les joueurs l'un après l'autre, toujours dans le même ordre : avec
/// beaucoup de tâches courtes, le premier servi fait plusieurs fois le tour de la liste et
/// prend les trois scans à lui seul.
/// </summary>
/// <remarks>Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.</remarks>
public static class ScanLimitRule
{
    /// <summary>
    /// Valeur de départ donnée au compteur de scans du jeu (<c>ShipStatus.numScans</c>) pour
    /// qu'il n'atteigne jamais sa limite.
    /// </summary>
    public const int LiftedCount = -1_000_000;

    /// <summary>Vrai si le mod lève la limite pour cette partie.</summary>
    /// <param name="visualTasks">Réglage « Tâches visuelles » : activé, le jeu n'a pas de limite.</param>
    /// <param name="modTaskCounts">Les nombres de tâches viennent des réglages du mod.</param>
    /// <param name="scanTogether">Option « Scan : plusieurs joueurs à la fois ».</param>
    public static bool ShouldLift(bool visualTasks, bool modTaskCounts, bool scanTogether) =>
        !visualTasks && (modTaskCounts || scanTogether);

    /// <summary>Vrai si le compteur lu après la distribution montre que la limite a bien été levée.</summary>
    public static bool WasLifted(int countAfter) => countAfter < 0;

    /// <summary>La décision en clair, pour le journal.</summary>
    public static string Explain(bool visualTasks, bool modTaskCounts, bool scanTogether)
    {
        if (visualTasks) return "pas de limite du jeu (tâches visuelles activées)";
        if (modTaskCounts) return "limite du jeu (3 scans par partie) levée : nombres de tâches réglés par le mod";
        if (scanTogether) return "limite du jeu (3 scans par partie) levée : option « plusieurs joueurs à la fois »";
        return "limite du jeu gardée (3 scans par partie) : tâches visuelles désactivées, aucun réglage de tâches du mod";
    }
}
