using System;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>Étapes de l'animation de chagrin, pour le journal.</summary>
public enum GriefStep
{
    /// <summary>Le personnage entre sur le bandeau.</summary>
    Enter,

    /// <summary>Il pleure, la bulle au cœur apparaît.</summary>
    Cry,

    /// <summary>Le cœur se fêle puis se brise.</summary>
    Break,

    /// <summary>Il tombe sur le ventre.</summary>
    Fall,

    /// <summary>Tout s'efface.</summary>
    Fade,
}

/// <summary>État du cœur dans la bulle.</summary>
public enum GriefHeart
{
    /// <summary>Entier.</summary>
    Whole,

    /// <summary>Fêlé : les deux moitiés encore jointes.</summary>
    Cracked,

    /// <summary>Brisé : les deux moitiés s'écartent.</summary>
    Broken,
}

/// <summary>Une image de l'animation : où en est chaque élément.</summary>
/// <param name="Enter">Entrée du personnage et du bandeau, de 0 (hors écran) à 1 (en place).</param>
/// <param name="Shake">Tremblement des sanglots, de -1 à 1 (gauche, droite) ; 0 hors des pleurs.</param>
/// <param name="Sob">Affaissement des sanglots, de 0 à 1 ; 0 hors des pleurs.</param>
/// <param name="Crying">Vrai tant que les larmes coulent.</param>
/// <param name="FallAngle">Angle de la chute vers l'avant, en degrés : 0 debout, 90 à plat ventre.</param>
/// <param name="BubbleScale">Taille de la bulle, 0 (pas encore là) à 1, avec un léger dépassement à l'apparition.</param>
/// <param name="BubbleAlpha">Opacité de la bulle, de 0 à 1.</param>
/// <param name="Heart">État du cœur.</param>
/// <param name="HeartSplit">Écartement des deux moitiés du cœur, de 0 à 1.</param>
/// <param name="Alpha">Opacité de l'ensemble, de 1 à 0 pendant le fondu de fin.</param>
public readonly record struct GriefFrame(
    float Enter,
    float Shake,
    float Sob,
    bool Crying,
    float FallAngle,
    float BubbleScale,
    float BubbleAlpha,
    GriefHeart Heart,
    float HeartSplit,
    float Alpha);

/// <summary>Une larme : place par rapport à la visière, en hauteurs de personnage, et opacité.</summary>
public readonly record struct GriefTear(float X, float Y, float Alpha);

/// <summary>
/// Animation de l'amoureux qui meurt de chagrin (demande de l'utilisateur le 13 décembre 2026 :
/// « mon personnage qui pleure avec une info bulle partant de lui avec un cœur brisé puis tombe
/// au sol »). Aperçu validé le même jour : 3,0 s, chute sur le ventre. Déroulé, en parts de la
/// durée : entrée (0 à 8 %), pleurs (10 à 56 %), bulle (16 à 24 %), cœur fêlé (28 %) puis brisé
/// (34 à 42 %), chute (56 à 72 %) avec un petit rebond, fondu (90 à 100 %).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class GriefRules
{
    /// <summary>Durée de l'animation, en secondes (validée par l'utilisateur).</summary>
    public const float Seconds = 3.0f;

    /// <summary>Nombre de larmes qui coulent en même temps, une de chaque côté tour à tour.</summary>
    public const int TearCount = 6;

    /// <summary>Durée de la chute d'une larme, en secondes.</summary>
    public const float TearSeconds = 0.52f;

    // Bornes des étapes, en parts de la durée.
    private const float EnterEnd = 0.08f;
    private const float CryStart = 0.10f;
    private const float CryEnd = 0.56f;
    private const float BubbleStart = 0.16f;
    private const float BubbleEnd = 0.24f;
    private const float CrackStart = 0.28f;
    private const float BreakStart = 0.34f;
    private const float BreakEnd = 0.42f;
    private const float FallStart = 0.56f;
    private const float FallEnd = 0.72f;
    private const float BounceEnd = 0.80f;
    private const float BubbleGoneStart = 0.58f;
    private const float BubbleGoneEnd = 0.68f;
    private const float FadeStart = 0.90f;

    // Rebond à l'atterrissage, en degrés.
    private const float BounceAngle = 6f;

    /// <summary>Moment où le cœur se fêle, en secondes : c'est là que le son peut marquer un coup.</summary>
    public const float CrackAt = CrackStart * Seconds;

    /// <summary>Moment où le personnage touche le sol, en secondes.</summary>
    public const float LandAt = FallEnd * Seconds;

    /// <summary>
    /// Vrai si l'animation se joue chez ce joueur : seulement chez l'amoureux qui meurt de
    /// chagrin, comme l'animation de meurtre du jeu que seule la victime voit.
    /// </summary>
    public static bool Plays(bool dyingIsLocalPlayer) => dyingIsLocalPlayer;

    /// <summary>
    /// Vrai si l'animation attend : une élimination est à l'écran (le partenaire vient d'être
    /// éjecté), on ne la cache pas ; l'animation se joue quand elle est finie.
    /// </summary>
    public static bool Waits(bool exileOnScreen) => exileOnScreen;

    /// <summary>Vrai quand l'animation est finie.</summary>
    public static bool Done(float elapsed) => elapsed >= Seconds;

    /// <summary>L'image de l'animation au bout de ce temps, en secondes.</summary>
    public static GriefFrame At(float elapsed)
    {
        var t = Math.Clamp(elapsed / Seconds, 0f, 1f);
        var crying = t > CryStart && t < CryEnd;

        var pop = Part(t, BubbleStart, BubbleEnd);
        // Dépassement à l'apparition : monte à 1,06 vers 60 % puis revient à 1.
        var bubbleScale = pop * (1.25f - (0.25f * pop));

        var fall = Part(t, FallStart, FallEnd);
        var angle = 90f * fall * fall;
        if (t > FallEnd && t < BounceEnd) angle -= BounceAngle * MathF.Sin(MathF.PI * Part(t, FallEnd, BounceEnd));

        var heart = t < CrackStart ? GriefHeart.Whole : t < BreakStart ? GriefHeart.Cracked : GriefHeart.Broken;

        return new GriefFrame(
            Enter: Part(t, 0f, EnterEnd),
            Shake: crying ? MathF.Sin(elapsed / 0.038f) : 0f,
            Sob: crying ? MathF.Abs(MathF.Sin(elapsed / 0.150f)) : 0f,
            Crying: crying,
            FallAngle: angle,
            BubbleScale: bubbleScale,
            BubbleAlpha: pop > 0f ? 1f - Part(t, BubbleGoneStart, BubbleGoneEnd) : 0f,
            Heart: heart,
            HeartSplit: Part(t, BreakStart, BreakEnd),
            Alpha: 1f - Part(t, FadeStart, 1f));
    }

    /// <summary>
    /// La larme numéro <paramref name="index"/> au bout de ce temps : elle part du bord de la
    /// visière, tombe en s'écartant et s'efface, puis recommence. Les larmes paires coulent d'un
    /// côté, les impaires de l'autre, décalées dans le temps.
    /// </summary>
    public static GriefTear Tear(int index, float elapsed, bool crying)
    {
        if (!crying) return new GriefTear(0f, 0f, 0f);

        var side = index % 2 == 0 ? -1f : 1f;
        var phase = (elapsed / TearSeconds) + ((float)index / TearCount);
        phase -= MathF.Floor(phase);
        return new GriefTear(
            X: side * (0.12f + (0.09f * phase)),
            Y: -((0.55f * phase) + (0.16f * phase * phase)),
            Alpha: 1f - phase);
    }

    /// <summary>Étape en cours, pour le journal.</summary>
    public static GriefStep Step(float elapsed)
    {
        var t = elapsed / Seconds;
        if (t < CryStart) return GriefStep.Enter;
        if (t < CrackStart) return GriefStep.Cry;
        if (t < FallStart) return GriefStep.Break;
        return t < FadeStart ? GriefStep.Fall : GriefStep.Fade;
    }

    // Avancement de 0 à 1 entre deux bornes.
    private static float Part(float t, float from, float to) => Math.Clamp((t - from) / (to - from), 0f, 1f);
}
