namespace ProjetMogus.Features.Roles;

/// <summary>
/// Règles d'un neutre mort (Bouffon, Pyromane, Vautour). Le jeu en fait un fantôme d'équipier ;
/// sans ces règles, ses tâches deviendraient de vraies tâches de l'équipage et il gagnerait
/// avec lui. Un neutre mort a perdu : il ne fait plus de tâches et ne gagne avec personne.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class NeutralGhostRules
{
    /// <summary>
    /// Vrai si ce joueur, une fois mort, n'a plus de camp : il était neutre, ou le Voleur lui a
    /// pris son rôle (demande de l'utilisateur, 4 décembre 2026 : « la victime perd, elle n'a
    /// plus de camp »). Les règles ci-dessous valent pour les deux.
    /// </summary>
    public static bool HasNoTeam(bool wasNeutral, bool wasRobbed) => wasNeutral || wasRobbed;

    /// <summary>
    /// Vrai si les tâches de ce joueur sortent du décompte de l'équipage : il devient fantôme
    /// et il était neutre de son vivant.
    /// </summary>
    public static bool LosesTasks(bool newRoleIsGhost, bool wasNeutral) => newRoleIsGhost && wasNeutral;

    /// <summary>
    /// Vrai si ce joueur peut se servir de cette console : un neutre mort ne garde que celles
    /// ouvertes aux imposteurs (réparation des sabotages), comme de son vivant.
    /// </summary>
    public static bool CanUseConsole(bool isDeadNeutral, bool consoleAllowsImpostors) => !isDeadNeutral || consoleAllowsImpostors;

    /// <summary>
    /// Vrai si ce joueur reste dans la liste des gagnants dressée d'après les rôles. Un neutre
    /// mort en sort, sauf quand la fin de partie est celle d'un rôle du mod : sa liste de
    /// gagnants est alors fixée par l'annonce de l'hôte (le Bouffon éliminé y figure, mort).
    /// </summary>
    public static bool KeepsWin(bool wasNeutral, bool isDead, bool modGameOver) => modGameOver || !(wasNeutral && isDead);
}
