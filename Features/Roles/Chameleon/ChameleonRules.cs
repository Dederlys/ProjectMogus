using System;

namespace ProjetMogus.Features.Roles.Chameleon;

/// <summary>
/// Règles du Caméléon, d'après Better Other Roles (voir docs/regles-roles-bor.md) : immobile,
/// il devient peu à peu transparent ; dès qu'il bouge, il redevient visible.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ChameleonRules
{
    /// <summary>Opacité la plus basse pour le porteur lui-même et pour les fantômes : ils le devinent toujours.</summary>
    public const float KnownMinimum = 0.5f;

    /// <summary>
    /// Opacité du Caméléon (1 = normal, 0 = invisible) : entière tant qu'il n'est pas immobile
    /// depuis le temps d'attente, puis elle descend en ligne droite jusqu'au minimum réglé
    /// pendant la durée du fondu.
    /// </summary>
    public static float Visibility(float stillSeconds, float holdSeconds, float fadeSeconds, float minimum)
    {
        minimum = Math.Clamp(minimum, 0f, 1f);
        if (stillSeconds <= holdSeconds) return 1f;
        if (fadeSeconds <= 0f) return minimum;

        var progress = Math.Clamp((stillSeconds - holdSeconds) / fadeSeconds, 0f, 1f);
        return 1f - ((1f - minimum) * progress);
    }

    /// <summary>
    /// Opacité montrée à ce spectateur : le porteur lui-même et les fantômes ne le voient jamais
    /// sous <see cref="KnownMinimum"/>, les autres voient l'opacité telle quelle.
    /// </summary>
    public static float ShownTo(float visibility, bool viewerIsSelf, bool viewerIsDead) =>
        viewerIsSelf || viewerIsDead ? Math.Max(visibility, KnownMinimum) : visibility;

    /// <summary>
    /// Vrai si le Caméléon est suivi en ce moment : vivant, introduction finie, hors réunion
    /// (éjection comprise), hors évent, et pas déjà rendu invisible par un autre effet (Ninja),
    /// qui garde la main. Le temps d'immobilité ne court donc pas pendant ces écrans : il est
    /// visible quand les joueurs apparaissent.
    /// </summary>
    public static bool IsTracked(bool alive, bool inIntro, bool inMeeting, bool inVent, bool hiddenByOtherEffect) =>
        alive && !inIntro && !inMeeting && !inVent && !hiddenByOtherEffect;
}
