using System;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>Étapes de l'animation de chagrin, pour le journal.</summary>
public enum GriefStep
{
    /// <summary>Éclair, la bande s'ouvre, le personnage apparaît.</summary>
    Enter,

    /// <summary>Il pleure, la bulle au cœur apparaît.</summary>
    Cry,

    /// <summary>Le cœur se fêle puis se brise.</summary>
    Break,

    /// <summary>Il tombe sur le ventre.</summary>
    Fall,

    /// <summary>La bande se referme.</summary>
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

/// <summary>Une image de l'animation : où en est chaque élément. Rien ne s'efface en fondu : tout apparaît et disparaît d'un coup.</summary>
/// <param name="Flash">Éclair blanc sur tout l'écran (première image seulement).</param>
/// <param name="BandScale">Hauteur de la bande, de 0 (fermée) à 1 (ouverte).</param>
/// <param name="BandAngle">Inclinaison de la bande pendant qu'elle s'ouvre ou se ferme, en degrés.</param>
/// <param name="Character">Vrai tant que le personnage est à l'écran.</param>
/// <param name="StretchX">Étirement du personnage en largeur (1 : normal).</param>
/// <param name="StretchY">Étirement du personnage en hauteur (1 : normal).</param>
/// <param name="Shake">Tremblement des sanglots : -1, 0 ou 1 (gauche, repos, droite).</param>
/// <param name="Crying">Vrai tant que les larmes coulent.</param>
/// <param name="FallAngle">Angle vers l'avant, en degrés : négatif pendant le recul, 0 debout, 90 à plat ventre.</param>
/// <param name="Lift">Rebond à l'atterrissage : 1 en l'air, 0 au sol.</param>
/// <param name="BubbleScale">Taille de la bulle : 0 (absente), puis un léger dépassement, puis 1.</param>
/// <param name="Heart">État du cœur.</param>
/// <param name="HeartPop">Taille du cœur : 1, et plus gros pendant l'image où il se fêle.</param>
/// <param name="HeartSplit">Écartement des deux moitiés du cœur, de 0 à 1.</param>
public readonly record struct GriefFrame(
    bool Flash,
    float BandScale,
    float BandAngle,
    bool Character,
    float StretchX,
    float StretchY,
    float Shake,
    bool Crying,
    float FallAngle,
    float Lift,
    float BubbleScale,
    GriefHeart Heart,
    float HeartPop,
    float HeartSplit);

/// <summary>Une larme : place par rapport à la visière, en hauteurs de personnage, et opacité (1 ou 0).</summary>
public readonly record struct GriefTear(float X, float Y, float Alpha);

/// <summary>
/// Animation de l'amoureux qui meurt de chagrin (demande de l'utilisateur le 13 décembre 2026 :
/// « mon personnage qui pleure avec une info bulle partant de lui avec un cœur brisé puis tombe
/// au sol » ; 3,0 s, chute sur le ventre). Reprise le 14 décembre à la manière des animations de
/// meurtre du jeu (« elle ne respecte pas trop la DA des animations de mort », variante à bulle
/// retenue) : images tenues un douzième de seconde, poses franches avec écrasements et
/// étirements, éclair blanc puis bande qui s'ouvre en trois crans, aucune entrée glissée, aucun
/// fondu. Le personnage regarde à droite, comme les victimes du jeu.
/// Déroulé, en images de 1/12 s : éclair (0), bande (1 à 3), personnage (3), pleurs (5 à 19),
/// bulle (6 à 19), cœur fêlé (10) puis brisé (12), recul et chute (20 à 26), rebond (27),
/// bande refermée (33 à 35). Les instants de la fêlure et de l'atterrissage sont ceux du son.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class GriefRules
{
    /// <summary>Durée de l'animation, en secondes (validée par l'utilisateur).</summary>
    public const float Seconds = 3.0f;

    /// <summary>Images par seconde : chaque pose est tenue un douzième de seconde, comme dans les animations du jeu.</summary>
    public const int FramesPerSecond = 12;

    /// <summary>Nombre de larmes qui coulent en même temps, une de chaque côté tour à tour.</summary>
    public const int TearCount = 6;

    /// <summary>Durée de la chute d'une larme, en secondes.</summary>
    public const float TearSeconds = 0.52f;

    // Numéros d'image où chaque chose commence.
    private const int BandOpenFrame = 3;
    private const int SettledFrame = 5;
    private const int BubbleFrame = 6;
    private const int CrackFrame = 10;
    private const int BreakFrame = 12;
    private const int FallFrame = 20;
    private const int LandFrame = 26;
    private const int BounceFrame = 27;
    private const int CloseFrame = 33;
    private const int LastFrame = 35;

    // Bande : hauteur et inclinaison des deux crans d'ouverture, repris à l'envers à la fermeture.
    private const float BandFirstScale = 0.3f;
    private const float BandSecondScale = 0.5f;
    private const float BandFirstAngle = 25f;
    private const float BandSecondAngle = -15f;

    // Poses : apparition écrasée puis étirée, sanglot, recul avant la chute, choc au sol.
    private const float AppearSquashX = 1.2f;
    private const float AppearSquashY = 0.75f;
    private const float AppearStretchX = 0.9f;
    private const float AppearStretchY = 1.12f;
    private const float SobX = 1.05f;
    private const float SobY = 0.93f;
    private const float LeanBackAngle = -10f;
    private const float ImpactX = 0.8f;
    private const float ImpactY = 1.12f;
    private const float CrackPop = 1.3f;
    private const float BubbleSmall = 0.5f;
    private const float BubbleOvershoot = 1.12f;

    // Fin de la course d'une larme où elle disparaît d'un coup.
    private const float TearGone = 0.8f;

    // Angles de la chute, une pose par image, de l'image de la chute + 2 à l'atterrissage.
    private static readonly float[] FallPoses = { 20f, 45f, 70f, 85f };

    /// <summary>Moment où le cœur se fêle, en secondes : le son y marque un craquement.</summary>
    public const float CrackAt = (float)CrackFrame / FramesPerSecond;

    /// <summary>Moment où le personnage touche le sol, en secondes : le son y marque un choc.</summary>
    public const float LandAt = (float)LandFrame / FramesPerSecond;

    /// <summary>Hauteur du personnage, en unités du jeu, quand la taille des victimes du jeu ne se lit pas : mesurée sur ses animations de meurtre.</summary>
    public const float MeasuredHeight = 1.9f;

    /// <summary>Bornes entre lesquelles la taille lue dans le jeu est crue.</summary>
    public const float MinHeight = 1.2f;
    public const float MaxHeight = 2.4f;

    /// <summary>
    /// Vrai si l'animation se joue : seulement chez l'amoureux qui meurt de chagrin, comme
    /// l'animation de meurtre du jeu que seule la victime voit, et seulement pour une mort en
    /// pleine manche. Après un vote, la seconde éjection montre déjà cette mort ; en réunion,
    /// les cases de vote cachaient une partie du personnage (décision de l'utilisateur,
    /// 14 décembre 2026 : « ne l'afficher que si le lover meurt pendant un round hors meeting »).
    /// </summary>
    public static bool Plays(bool dyingIsLocalPlayer, bool inRound) => dyingIsLocalPlayer && inRound;

    /// <summary>Vrai si la taille des victimes lue dans le jeu est crédible, donc employée.</summary>
    /// <param name="modelHeight">Hauteur du modèle de personnage à l'échelle 1.</param>
    /// <param name="gameVictimScale">Échelle des victimes dans les animations de meurtre du jeu, 0 si illisible.</param>
    public static bool UsesGameScale(float modelHeight, float gameVictimScale)
    {
        var height = modelHeight * gameVictimScale;
        return height >= MinHeight && height <= MaxHeight;
    }

    /// <summary>
    /// Hauteur du personnage : celle des victimes des animations de meurtre du jeu (demande de
    /// l'utilisateur, 14 décembre 2026 : « regarde le ratio de taille des mogus par rapport à la
    /// bande et applique le même »), ou la hauteur mesurée si celle du jeu est illisible ou absurde.
    /// </summary>
    public static float CharacterHeight(float modelHeight, float gameVictimScale) =>
        UsesGameScale(modelHeight, gameVictimScale) ? modelHeight * gameVictimScale : MeasuredHeight;

    /// <summary>Vrai quand l'animation est finie.</summary>
    public static bool Done(float elapsed) => elapsed >= Seconds;

    /// <summary>Numéro de l'image tenue à ce moment : le temps avance par douzièmes de seconde.</summary>
    public static int FrameIndex(float elapsed) =>
        Math.Clamp((int)MathF.Floor((elapsed * FramesPerSecond) + 0.001f), 0, LastFrame + 1);

    /// <summary>L'image de l'animation au bout de ce temps, en secondes.</summary>
    public static GriefFrame At(float elapsed)
    {
        var n = FrameIndex(elapsed);
        var character = n >= BandOpenFrame && n < CloseFrame;
        var crying = n >= SettledFrame && n < FallFrame;

        var (bandScale, bandAngle) = Band(n);
        var (stretchX, stretchY) = Stretch(n, crying);

        var heart = n < CrackFrame ? GriefHeart.Whole : n < BreakFrame ? GriefHeart.Cracked : GriefHeart.Broken;

        return new GriefFrame(
            Flash: n == 0,
            BandScale: bandScale,
            BandAngle: bandAngle,
            Character: character,
            StretchX: stretchX,
            StretchY: stretchY,
            Shake: crying ? (n % 2 == 0 ? -1f : 1f) : 0f,
            Crying: crying,
            FallAngle: Fall(n),
            Lift: n == BounceFrame ? 1f : 0f,
            BubbleScale: Bubble(n),
            Heart: heart,
            HeartPop: n == CrackFrame ? CrackPop : 1f,
            HeartSplit: n < BreakFrame ? 0f : Math.Min(1f, (n - BreakFrame + 1) * 0.4f));
    }

    /// <summary>
    /// La larme numéro <paramref name="index"/> au bout de ce temps : elle part du bord de la
    /// visière, tombe en s'écartant, disparaît d'un coup, puis recommence. Les larmes paires
    /// coulent d'un côté, les impaires de l'autre, décalées dans le temps. Elle avance par
    /// douzièmes de seconde, comme le reste.
    /// </summary>
    public static GriefTear Tear(int index, float elapsed, bool crying)
    {
        if (!crying) return new GriefTear(0f, 0f, 0f);

        var held = (float)FrameIndex(elapsed) / FramesPerSecond;
        var side = index % 2 == 0 ? -1f : 1f;
        var phase = (held / TearSeconds) + ((float)index / TearCount);
        phase -= MathF.Floor(phase);
        return new GriefTear(
            X: side * (0.12f + (0.09f * phase)),
            Y: -((0.55f * phase) + (0.16f * phase * phase)),
            Alpha: phase < TearGone ? 1f : 0f);
    }

    /// <summary>Étape en cours, pour le journal.</summary>
    public static GriefStep Step(float elapsed)
    {
        var n = FrameIndex(elapsed);
        if (n < SettledFrame) return GriefStep.Enter;
        if (n < CrackFrame) return GriefStep.Cry;
        if (n < FallFrame) return GriefStep.Break;
        return n < CloseFrame ? GriefStep.Fall : GriefStep.Fade;
    }

    // Bande : fermée pendant l'éclair, ouverte en trois crans, refermée de même à la fin.
    private static (float Scale, float Angle) Band(int n)
    {
        if (n <= 0 || n > LastFrame - 1) return (0f, 0f);
        if (n == 1 || n == CloseFrame + 1) return (BandFirstScale, BandFirstAngle);
        if (n == 2 || n == CloseFrame) return (BandSecondScale, BandSecondAngle);
        return (1f, 0f);
    }

    // Écrasements et étirements : à l'apparition, à chaque sanglot, au choc sur le sol.
    private static (float X, float Y) Stretch(int n, bool crying)
    {
        if (n == BandOpenFrame) return (AppearSquashX, AppearSquashY);
        if (n == BandOpenFrame + 1) return (AppearStretchX, AppearStretchY);
        if (n == LandFrame) return (ImpactX, ImpactY);
        // Un sanglot toutes les quatre images, tenu deux images.
        return crying && (n / 2) % 2 == 1 ? (SobX, SobY) : (1f, 1f);
    }

    // Chute : deux images de recul, puis une pose par image jusqu'à plat ventre.
    private static float Fall(int n)
    {
        if (n < FallFrame) return 0f;
        if (n < FallFrame + 2) return LeanBackAngle;

        var pose = n - (FallFrame + 2);
        return pose < FallPoses.Length ? FallPoses[pose] : 90f;
    }

    // Bulle : petite, trop grande, à sa taille ; elle saute au début de la chute.
    private static float Bubble(int n)
    {
        if (n < BubbleFrame || n > FallFrame) return 0f;
        if (n == BubbleFrame || n == FallFrame) return BubbleSmall;
        return n == BubbleFrame + 1 ? BubbleOvershoot : 1f;
    }
}
