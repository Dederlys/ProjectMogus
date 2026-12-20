using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Dézoom des fantômes (demande de l'utilisateur, 19 décembre 2026) : un équipier ou un neutre
/// mort peut éloigner la vue, jusqu'à voir toute la carte, par deux boutons « − » et « + ». C'est
/// du confort de spectateur. Les imposteurs morts ne l'ont pas : ils sabotent encore.
/// La vue reste toujours centrée sur le fantôme ; chaque « − » montre deux fois plus loin, et le
/// dernier niveau montre toute la carte d'où qu'il se trouve dessus. L'interface garde sa taille
/// à l'écran, fenêtres des tâches comprises : le fantôme fait ses tâches sans quitter la vue
/// éloignée.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class GhostZoomRules
{
    /// <summary>Niveau de la vue du jeu.</summary>
    public const int Base = 0;

    /// <summary>Demi-hauteur de la vue du jeu, quand celle de la caméra n'a pas pu être lue.</summary>
    public const float BaseSize = 3f;

    /// <summary>Chaque « − » montre deux fois plus loin.</summary>
    public const float StepFactor = 2f;

    /// <summary>Un niveau intermédiaire à moins d'un quart du dernier ne sert à rien : il est sauté.</summary>
    public const float CloseEnough = 1.25f;

    /// <summary>Marge autour de la carte entière.</summary>
    public const float Margin = 1.05f;

    /// <summary>Plafond de la vue : au-delà, les personnages ne se distinguent plus.</summary>
    public const float MaxSize = 45f;

    /// <summary>
    /// Vrai si le joueur local peut éloigner la vue : réglage actif, partie en cours, il est mort,
    /// il n'est pas imposteur, et il n'y a ni réunion ni éjection à l'écran.
    /// </summary>
    public static bool Allowed(bool optionEnabled, bool inGame, bool isDead, bool isImpostor, bool meetingOrExile) =>
        optionEnabled && inGame && isDead && !isImpostor && !meetingOrExile;

    /// <summary>Vrai si le bouton « − » est affiché : permis, et la vue peut encore s'éloigner.</summary>
    public static bool ShowsOut(bool allowed, int level, int levelCount) => allowed && level < levelCount - 1;

    /// <summary>Vrai si le bouton « + » est affiché : permis, et la vue est éloignée.</summary>
    public static bool ShowsIn(bool allowed, int level) => allowed && level > Base;

    /// <summary>Niveau après un clic sur « − ».</summary>
    public static int Out(int level, int levelCount) => Math.Clamp(level + 1, Base, Math.Max(Base, levelCount - 1));

    /// <summary>Niveau après un clic sur « + ».</summary>
    public static int In(int level) => Math.Max(Base, level - 1);

    /// <summary>
    /// Demi-hauteur de la vue qui montre toute la carte, la vue étant centrée sur le fantôme où
    /// qu'il soit sur la carte : la carte entière de chaque côté de lui, avec une marge. Au moins
    /// un cran de dézoom, au plus le plafond ; carte de taille inconnue : deux crans.
    /// </summary>
    /// <param name="baseSize">Demi-hauteur de la vue du jeu.</param>
    /// <param name="mapWidth">Largeur de la carte, ou 0 si inconnue.</param>
    /// <param name="mapHeight">Hauteur de la carte, ou 0 si inconnue.</param>
    /// <param name="aspect">Largeur de l'écran divisée par sa hauteur.</param>
    public static float WholeMapSize(float baseSize, float mapWidth, float mapHeight, float aspect)
    {
        if (!(baseSize > 0f)) baseSize = BaseSize;

        var oneStep = baseSize * StepFactor;
        if (!(mapWidth > 0f) || !(mapHeight > 0f) || !(aspect > 0f)) return Math.Min(oneStep * StepFactor, MaxSize);

        var fit = Math.Max(mapHeight, mapWidth / aspect) * Margin;
        return Math.Clamp(fit, oneStep, MaxSize);
    }

    /// <summary>
    /// Demi-hauteur de la vue à chaque niveau : la vue du jeu, puis deux fois plus loin à chaque
    /// cran tant que cela reste nettement en deçà de la carte entière, puis la carte entière.
    /// </summary>
    public static float[] Sizes(float baseSize, float mapWidth, float mapHeight, float aspect)
    {
        if (!(baseSize > 0f)) baseSize = BaseSize;

        var whole = WholeMapSize(baseSize, mapWidth, mapHeight, aspect);
        var sizes = new List<float> { baseSize };
        for (var size = baseSize * StepFactor; size * CloseEnough < whole; size *= StepFactor) sizes.Add(size);
        sizes.Add(whole);
        return sizes.ToArray();
    }

    /// <summary>
    /// Agrandissement à donner à l'interface pour qu'elle garde sa taille à l'écran : elle est
    /// dessinée par une caméra qui s'éloigne avec celle du jeu.
    /// </summary>
    public static float HudScale(float size, float baseSize) => baseSize > 0f && size > 0f ? size / baseSize : 1f;

    /// <summary>
    /// Vrai si le « mode tâche » doit être en place : vue éloignée, et une tâche ouverte ou dont
    /// la fenêtre existe encore (animation de fermeture). Dans ce mode, caméras et interface ont
    /// leur taille normale et le décor éloigné est dessiné à part : une tâche n'est juste que si
    /// rien n'est agrandi (décision de l'utilisateur, 20 décembre 2026).
    /// </summary>
    public static bool TaskMode(bool farView, bool taskOpen, bool windowStillThere) =>
        farView && (taskOpen || windowStillThere);

    /// <summary>Nom du niveau, pour le journal.</summary>
    public static string Name(int level, int levelCount)
    {
        if (level <= Base) return "vue du jeu";
        return level >= levelCount - 1 ? "carte entière" : $"vue éloignée, cran {level}";
    }

    /// <summary>Raison pour laquelle le dézoom n'est pas permis, pour le journal.</summary>
    public static string WhyNot(bool optionEnabled, bool inGame, bool isDead, bool isImpostor, bool meetingOrExile)
    {
        if (!optionEnabled) return "réglage coupé";
        if (!inGame) return "pas de partie en cours";
        if (!isDead) return "le joueur est vivant";
        if (isImpostor) return "le joueur est imposteur (il sabote encore)";
        return meetingOrExile ? "réunion ou éjection à l'écran" : "permis";
    }
}
