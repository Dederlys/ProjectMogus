using System;

namespace ProjetMogus.Features.Roles.Bait;

/// <summary>Ce que fait le jeu du tueur à la fin du délai de l'Appât.</summary>
public enum BaitReportDecision
{
    /// <summary>Le tueur signale le corps : une réunion commence.</summary>
    Report,

    /// <summary>Le tueur est mort entre-temps : un mort ne signale pas.</summary>
    KillerDead,

    /// <summary>Une réunion a déjà commencé : rien à signaler.</summary>
    MeetingStarted,

    /// <summary>La partie est finie.</summary>
    GameOver,
}

/// <summary>
/// Règles de l'Appât, d'après Better Other Roles (voir docs/regles-roles-bor.md) : quand il
/// est tué, son tueur signale lui-même le corps après un délai tiré entre deux bornes.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class BaitRule
{
    /// <summary>
    /// Vrai si ce meurtre déclenche l'Appât : la victime est un Appât et son tueur est un autre
    /// joueur (un Shérif Appât qui meurt de son propre tir n'a personne pour le signaler). Une mort
    /// par la bombe du Poseur de bombe ne le déclenche pas (décision de l'utilisateur) : le Poseur
    /// est alors l'auteur du meurtre pour le jeu, mais il n'a pas tué de sa main.
    /// </summary>
    public static bool Triggers(bool targetIsBait, bool killerIsTarget, bool killedByBomb) =>
        targetIsBait && !killerIsTarget && !killedByBomb;

    /// <summary>
    /// Délai avant le signalement, en secondes entières : au hasard entre les deux bornes
    /// incluses ; un minimum plus grand que le maximum est ramené au maximum.
    /// </summary>
    /// <param name="pick">Tirage d'un entier entre deux bornes incluses.</param>
    public static int Delay(int min, int max, Func<int, int, int> pick)
    {
        max = Math.Max(0, max);
        min = Math.Clamp(min, 0, max);
        return min == max ? max : Math.Clamp(pick(min, max), min, max);
    }

    /// <summary>Décision prise à la fin du délai.</summary>
    public static BaitReportDecision Decide(bool killerIsAlive, bool meetingStarted, bool gameOver)
    {
        if (gameOver) return BaitReportDecision.GameOver;
        if (meetingStarted) return BaitReportDecision.MeetingStarted;
        return killerIsAlive ? BaitReportDecision.Report : BaitReportDecision.KillerDead;
    }

    /// <summary>La décision en clair, pour le journal.</summary>
    public static string Explain(BaitReportDecision decision) => decision switch
    {
        BaitReportDecision.Report => "le tueur signale le corps",
        BaitReportDecision.KillerDead => "pas de signalement : le tueur est mort entre-temps",
        BaitReportDecision.MeetingStarted => "pas de signalement : une réunion a déjà commencé",
        _ => "pas de signalement : la partie est finie",
    };
}
