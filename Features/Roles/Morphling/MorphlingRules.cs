namespace ProjetMogus.Features.Roles.Morphling;

/// <summary>
/// Règles du Morphling, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il prend
/// un échantillon d'un joueur, puis, quand il veut, son apparence pour une durée réglée.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class MorphlingRules
{
    /// <summary>Courte pause du bouton après la prise d'échantillon, qui confirme le clic.</summary>
    public const float SampleEffectSeconds = 1f;

    /// <summary>Vrai si ce joueur peut servir d'échantillon : vivant, visible (pas dans un évent), pas le Morphling lui-même.</summary>
    public static bool CanSample(bool targetAlive, bool targetIsSelf, bool targetInVent) => targetAlive && !targetIsSelf && !targetInVent;

    /// <summary>Vrai si le Morphling peut prendre l'apparence : un échantillon en poche, et libre de ses mouvements.</summary>
    public static bool CanMorph(bool hasSample, bool canMove) => hasSample && canMove;

    /// <summary>Durée pendant laquelle le bouton est occupé après un clic : une seconde pour l'échantillon, la durée réglée pour l'apparence.</summary>
    public static float EffectSeconds(bool clickWasSample, float morphDuration) => clickWasSample ? SampleEffectSeconds : morphDuration;

    /// <summary>
    /// Délai du bouton quand il se libère : presque rien après la prise d'échantillon (il reste
    /// à s'en servir), le délai réglé une fois l'apparence rendue.
    /// </summary>
    public static float CooldownAfterEffect(bool hasSample, float cooldown) => hasSample ? 0.1f : cooldown;

    /// <summary>Vrai si le changement d'apparence annoncé est accepté : il vient bien du Morphling vivant, hors réunion, pour un joueur connu.</summary>
    public static bool AcceptsMorph(bool senderIsMorphling, bool senderAlive, bool targetKnown, bool inMeeting) =>
        senderIsMorphling && senderAlive && targetKnown && !inMeeting;

    /// <summary>Vrai si l'apparence empruntée est rendue : durée écoulée, Morphling mort, ou réunion.</summary>
    public static bool MorphEnds(float secondsLeft, bool morphlingAlive, bool inMeeting) => secondsLeft <= 0f || !morphlingAlive || inMeeting;

    /// <summary>Vrai si l'échantillon est gardé : il est perdu à chaque réunion.</summary>
    public static bool KeepsSample(bool meetingHappened) => !meetingHappened;
}
