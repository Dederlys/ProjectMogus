using System;

namespace ProjetMogus.Features.Roles.Bloody;

/// <summary>Ce que fait une traînée à une image.</summary>
public enum BloodyStep
{
    /// <summary>Rien à poser cette fois (trop tôt, trop peu bougé, ou tueur dans un évent).</summary>
    Nothing,

    /// <summary>Une goutte à poser aux pieds du tueur.</summary>
    Drop,

    /// <summary>La durée réglée est écoulée.</summary>
    EndedTime,

    /// <summary>Le tueur est mort ou a quitté la partie.</summary>
    EndedKillerDead,

    /// <summary>Une réunion commence : la traînée et ses gouttes disparaissent.</summary>
    EndedMeeting,
}

/// <summary>
/// Règles du Sanglant, d'après Better Other Roles (voir docs/regles-roles-bor.md) : quand un
/// Sanglant est tué par un autre joueur, son tueur laisse des gouttes de sang de la couleur de
/// la victime pendant un temps réglé. Écarts voulus avec le mod d'origine : une goutte toutes
/// les 0,25 s seulement si le tueur a bougé, rien dans un évent, tout s'arrête à la réunion, et
/// un second Sanglant tué pendant une traînée la remplace (couleur et durée neuves).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class BloodyRules
{
    /// <summary>Temps minimal entre deux gouttes, en secondes.</summary>
    public const float DropInterval = 0.25f;

    /// <summary>Déplacement minimal du tueur depuis la dernière goutte pour en poser une autre.</summary>
    public const float MinMove = 0.15f;

    /// <summary>Durée de vie d'une goutte, en secondes : de l'opacité entière à zéro.</summary>
    public const float DropLifetime = 10f;

    /// <summary>
    /// Vrai si ce meurtre lance une traînée : la victime est un Sanglant réellement morte, tuée
    /// par un autre joueur (pas un tir sur soi-même), hors réunion, et pas par la bombe du Poseur
    /// de bombe (décision de l'utilisateur : la traînée n'a de sens que derrière un tueur qui
    /// s'éloigne de sa victime).
    /// </summary>
    public static bool Triggers(bool targetIsBloody, bool targetIsDead, bool killerIsTarget, bool inMeeting, bool killedByBomb) =>
        targetIsBloody && targetIsDead && !killerIsTarget && !inMeeting && !killedByBomb;

    /// <summary>Opacité d'une goutte posée il y a <paramref name="age"/> secondes : de 1 à 0, en ligne droite.</summary>
    public static float DropOpacity(float age) => Math.Clamp(1f - (age / DropLifetime), 0f, 1f);

    /// <summary>Vrai si la goutte est à détruire : sa vie est écoulée.</summary>
    public static bool DropIsGone(float age) => age >= DropLifetime;

    /// <summary>La décision en clair, pour le journal.</summary>
    public static string Explain(BloodyStep step) => step switch
    {
        BloodyStep.EndedTime => "la durée est écoulée",
        BloodyStep.EndedKillerDead => "le tueur est mort",
        BloodyStep.EndedMeeting => "une réunion commence",
        _ => "en cours",
    };
}

/// <summary>
/// Une traînée en cours, pour un tueur : la couleur de sa victime, le temps restant, et de
/// quoi décider à chaque image s'il faut poser une goutte. Sans dépendance au jeu.
/// </summary>
public sealed class BloodyTrail
{
    private float _sinceDrop = BloodyRules.DropInterval;
    private bool _hasLast;
    private float _lastX;
    private float _lastY;

    public BloodyTrail(int colorId, float duration)
    {
        ColorId = colorId;
        SecondsLeft = duration;
    }

    /// <summary>Couleur de la victime (index de la palette des joueurs).</summary>
    public int ColorId { get; }

    public float SecondsLeft { get; private set; }

    /// <summary>
    /// Fait avancer la traînée d'une image. La première goutte tombe tout de suite, les
    /// suivantes au plus toutes les <see cref="BloodyRules.DropInterval"/> secondes et une fois le
    /// tueur éloigné d'au moins <see cref="BloodyRules.MinMove"/> de la dernière.
    /// </summary>
    public BloodyStep Step(float deltaTime, float x, float y, bool killerAlive, bool inMeeting, bool killerInVent)
    {
        if (inMeeting) return BloodyStep.EndedMeeting;
        if (!killerAlive) return BloodyStep.EndedKillerDead;

        SecondsLeft -= deltaTime;
        if (SecondsLeft <= 0f) return BloodyStep.EndedTime;

        _sinceDrop += deltaTime;
        if (killerInVent || _sinceDrop < BloodyRules.DropInterval) return BloodyStep.Nothing;

        if (_hasLast)
        {
            var dx = x - _lastX;
            var dy = y - _lastY;
            if ((dx * dx) + (dy * dy) < BloodyRules.MinMove * BloodyRules.MinMove) return BloodyStep.Nothing;
        }

        _sinceDrop = 0f;
        _hasLast = true;
        _lastX = x;
        _lastY = y;
        return BloodyStep.Drop;
    }
}
