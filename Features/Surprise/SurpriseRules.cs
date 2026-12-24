namespace ProjetMogus.Features.Surprise;

/// <summary>Où en est une partie « Surprise », d'après le nombre de joueurs vivants.</summary>
public enum SurpriseOutcome
{
    /// <summary>Au moins deux vivants : la partie continue.</summary>
    Continues,

    /// <summary>Un seul vivant : il gagne.</summary>
    LastSurvivor,

    /// <summary>Plus personne (deux derniers morts ensemble, dernier joueur parti) : personne ne gagne.</summary>
    NobodyLeft,
}

/// <summary>
/// Règles du réglage « Surprise » (demande de l'utilisateur, 24 décembre 2026) : tout le monde
/// est imposteur, chacun peut tuer n'importe qui, et la partie s'arrête au dernier survivant.
/// Personne ne voit les autres comme imposteurs : chacun se croit seul. Logique pure, sans le
/// jeu ni MiraAPI ; les branchements sont dans <c>SurpriseMode</c>.
/// </summary>
public static class SurpriseRules
{
    /// <summary>
    /// Le mode joue-t-il ? Seulement en partie classique : ni cache-cache, ni mode d'un autre
    /// mod, ni mode Entraînement (où le réglage resté coché arrêterait la partie au premier mort).
    /// </summary>
    public static bool IsOn(bool optionChecked, bool classicMode, bool freeplay) =>
        optionChecked && classicMode && !freeplay;

    /// <summary>
    /// Cible du bouton Tuer : tout autre joueur vivant et présent, imposteur ou non. Comme dans
    /// le jeu, pas un joueur dans un évent ni sur une plateforme en mouvement.
    /// </summary>
    public static bool CanTarget(bool targetIsSelf, bool targetIsAlive, bool targetIsConnected, bool targetInVent, bool targetOnPlatform) =>
        !targetIsSelf && targetIsAlive && targetIsConnected && !targetInVent && !targetOnPlatform;

    /// <summary>
    /// Pseudo en rouge et place à l'introduction : seulement soi-même. Les autres sont montrés
    /// comme des équipiers, vivants ou morts, pour celui qui regarde comme pour les fantômes.
    /// </summary>
    public static bool ShownAsImpostor(bool isViewer) => isViewer;

    /// <summary>Suite de la partie d'après le nombre de joueurs vivants et présents.</summary>
    public static SurpriseOutcome Outcome(int alive) => alive switch
    {
        >= 2 => SurpriseOutcome.Continues,
        1 => SurpriseOutcome.LastSurvivor,
        _ => SurpriseOutcome.NobodyLeft,
    };

    /// <summary>
    /// Une fin de partie passe-t-elle ? Celle du mode, et le bouton « Fin » de l'hôte en partie
    /// de test. Toutes celles du jeu sont retenues : avec dix imposteurs et aucun équipier, il
    /// donnerait la victoire aux imposteurs dès la première image.
    /// </summary>
    public static bool LetsGameEnd(bool isSurpriseEnd, bool askedByHostTool) => isSurpriseEnd || askedByHostTool;

    /// <summary>
    /// L'annonce de fin est-elle recevable ? Un gagnant au plus, et vivant ; aucun gagnant quand
    /// il ne reste personne.
    /// </summary>
    public static bool IsValidWin(int winnerCount, bool winnerIsAlive) =>
        winnerCount == 0 || (winnerCount == 1 && winnerIsAlive);
}
