using System;

namespace ProjetMogus.Features.Roles.Detective;

/// <summary>Ce que le Détective apprend en signalant un corps.</summary>
public enum DetectiveReport
{
    /// <summary>Corps très récent : le nom du tueur.</summary>
    KillerName,

    /// <summary>Corps récent : si la couleur du tueur est claire ou sombre.</summary>
    KillerColorType,

    /// <summary>Corps trop ancien : rien.</summary>
    TooOld,
}

/// <summary>
/// Règles du Détective, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il voit
/// des empreintes de pas sous les joueurs, et apprend quelque chose du tueur en signalant un
/// corps assez tôt.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class DetectiveRules
{
    /// <summary>Vrai si ce joueur laisse une empreinte : vivant, pas le Détective lui-même, pas dans un évent.</summary>
    public static bool LeavesFootprint(bool isAlive, bool isDetective, bool inVent) => isAlive && !isDetective && !inVent;

    /// <summary>Opacité d'une empreinte : pleine à la pose, elle s'efface régulièrement jusqu'à la fin de sa durée.</summary>
    public static float FootprintAlpha(float age, float duration)
    {
        if (duration <= 0f || age >= duration) return 0f;
        return Math.Clamp(1f - (age / duration), 0f, 1f);
    }

    /// <summary>
    /// Information donnée par un corps signalé : le nom du tueur sous le premier délai, le type
    /// de couleur sous le second, plus rien ensuite. Avec le premier délai à 0 (défaut), le nom
    /// n'est jamais donné.
    /// </summary>
    public static DetectiveReport ReportOf(float secondsSinceKill, float nameTime, float colorTime)
    {
        if (secondsSinceKill < nameTime) return DetectiveReport.KillerName;
        return secondsSinceKill < colorTime ? DetectiveReport.KillerColorType : DetectiveReport.TooOld;
    }
}
