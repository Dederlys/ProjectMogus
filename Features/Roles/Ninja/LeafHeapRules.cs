using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>Disposition d'un tas de feuilles (docs/propositions/ninja-feuilles.py).</summary>
public enum LeafHeapKind
{
    /// <summary>Disposition B, « bourrelet » : plusieurs couches en couronne, trou bien visible.</summary>
    Ring,

    /// <summary>Disposition D, « bourrelet soufflé » : la même, avec des feuilles éparpillées autour.</summary>
    BlownRing,
}

/// <summary>Une feuille du tas, dans le repère du tas (unités du dessin, x vers la droite, y vers le haut).</summary>
/// <param name="X">Position du pied de la feuille.</param>
/// <param name="Y">Position du pied de la feuille (plus petit = plus près du joueur qui regarde).</param>
/// <param name="Lift">Hauteur de la feuille au-dessus du sol : elle est dessinée d'autant plus haut.</param>
/// <param name="Angle">Rotation de la feuille, en degrés.</param>
/// <param name="Scale">Taille de la feuille par rapport à son dessin.</param>
/// <param name="Image">Laquelle des deux feuilles (0 ou 1).</param>
/// <param name="Shade">Clarté de la feuille, de 0 à 1 : celles du dessus sont plus claires, ce qui fait le relief.</param>
public readonly record struct Leaf(float X, float Y, float Lift, float Angle, float Scale, int Image, float Shade);

/// <summary>
/// Trace du Ninja de la version artistes : un tas de feuilles disposé par le code à partir de
/// deux images de feuille (choix de l'utilisateur, 20 décembre 2026 ; dispositions B et D de
/// docs/propositions/ninja-feuilles.py, tirées au hasard à parts égales). Tout ce qui se décide
/// sans le jeu est ici : quelle disposition, où va chaque feuille, quelle teinte.
/// </summary>
/// <remarks>
/// Aucun message réseau en plus : chaque joueur calcule le tas à partir de la position de la
/// trace, qu'il a déjà reçue. Les nombres au hasard viennent d'un générateur écrit ici, pour que
/// le PC et le téléphone tirent les mêmes ; ceux de .NET ne sont pas garantis identiques d'une
/// version de .NET à l'autre.
/// </remarks>
public static class LeafHeapRules
{
    /// <summary>
    /// Unités du dessin pour une unité du jeu : la couronne (184 unités de large avec ses
    /// feuilles) fait la largeur de la trace d'origine, 1,06 unité du jeu.
    /// </summary>
    public const float DrawingUnitsPerWorldUnit = 174f;

    /// <summary>Écrasement vertical des feuilles et de la couronne : le tas est vu de biais.</summary>
    public const float LeafSquash = 0.68f;
    public const float RingSquash = 0.52f;

    /// <summary>Ombre sous le tas : une ellipse sombre plus large que la couronne, un peu plus bas.</summary>
    public const float ShadowRadius = RingRadius + RingWidth + 16f;
    public const float ShadowDrop = 4f;
    public const float ShadowAlpha = 0.42f;

    /// <summary>Part du rayon de l'ombre qui est pleine ; au-delà, elle s'efface jusqu'au bord.</summary>
    public const float ShadowCore = 0.72f;

    /// <summary>
    /// Teinte la plus sombre d'un tas. La trace d'un Ninja de couleur sombre commence noire : en
    /// noir pur, les feuilles ne seraient plus qu'une tache, sans relief.
    /// </summary>
    public const float DarkestRed = 0.28f;
    public const float DarkestGreen = 0.28f;
    public const float DarkestBlue = 0.30f;

    // Dispositions B et D : nombre de feuilles, rayon et largeur de la couronne, hauteur du tas,
    // taille des feuilles, nombre de feuilles éparpillées (D seulement).
    private const int RingLeaves = 96;
    private const float RingRadius = 60f;
    private const float RingWidth = 22f;
    private const float HeapHeight = 15f;
    private const float LeafScale = 0.95f;
    private const int BlownLeaves = 11;

    /// <summary>Écart de profondeur entre deux feuilles : les plus proches de l'écran passent devant.</summary>
    public const float DepthStep = 0.00001f;

    /// <summary>
    /// Épaisseur du tas en profondeur : la place de la disposition la plus fournie. La trace est
    /// posée d'autant plus loin, pour qu'aucune feuille ne passe devant un joueur.
    /// </summary>
    public const float Thickness = (RingLeaves + BlownLeaves) * DepthStep;
    private const float BlownShade = 0.25f;

    // Clarté d'une feuille : de 58 % au sol à 100 % en haut du tas.
    private const float ShadeAtGround = 0.58f;

    // Graine de la forme commune à tous les tas ; celle des petites différences vient de la trace.
    private const uint ShapeSeed = 7;

    // La position d'une trace voyage sur deux nombres de 16 bits par axe, de -50 à 50 (Reactor
    // 2.5.1) : des cases de 64 pas, soit un dixième d'unité environ.
    private const float NetworkMin = -50f;
    private const float NetworkSpan = 100f;
    private const float NetworkSteps = 65535f;
    private const int CellShift = 6;

    /// <summary>
    /// Graine du tas d'une trace posée à cet endroit : la même chez tous les joueurs.
    /// </summary>
    /// <remarks>
    /// Le joueur qui envoie la trace garde sa position exacte, les autres reçoivent celle que le
    /// réseau a ramenée à un pas entier (arrondie vers le bas). Chez l'envoyeur on refait donc le
    /// même arrondi vers le bas ; chez les autres, la position est déjà sur un pas, à l'erreur de
    /// calcul près, et on prend le pas le plus proche. Les deux tombent sur le même pas.
    /// </remarks>
    /// <param name="sentFromHere">Vrai chez le joueur qui a envoyé la trace.</param>
    public static uint Seed(float x, float y, bool sentFromHere)
    {
        var cellX = (uint)(NetworkStep(x, sentFromHere) >> CellShift);
        var cellY = (uint)(NetworkStep(y, sentFromHere) >> CellShift);
        return Mix((cellX * 0x9E3779B1u) ^ Mix(cellY + 0x85EBCA6Bu));
    }

    /// <summary>Disposition du tas de cette graine : B ou D, à parts égales.</summary>
    public static LeafHeapKind Kind(uint seed) => (Mix(seed) & 1u) == 0u ? LeafHeapKind.Ring : LeafHeapKind.BlownRing;

    /// <summary>
    /// Teinte d'un tas pour cette couleur de trace : la même, sans descendre sous le gris très
    /// sombre. Une trace blanche reste blanche, une trace noire devient gris très sombre, et les
    /// deux finissent du même vert.
    /// </summary>
    public static (float Red, float Green, float Blue) Tint(float red, float green, float blue) =>
        (Math.Max(red, DarkestRed), Math.Max(green, DarkestGreen), Math.Max(blue, DarkestBlue));

    /// <summary>
    /// Feuilles du tas, de la plus lointaine à la plus proche : c'est l'ordre dans lequel les
    /// dessiner pour que les plus proches recouvrent les autres.
    /// </summary>
    public static List<Leaf> Layout(LeafHeapKind kind, uint seed)
    {
        var shape = new Dice(ShapeSeed);
        var jitter = new Dice(seed);
        var leaves = new List<Leaf>(RingLeaves + BlownLeaves);

        for (var i = 0; i < RingLeaves; i++)
        {
            // Réparties autour de la couronne par le nombre d'or : jamais deux voisines au même angle.
            var turn = (i * 0.61803f) % 1f;
            var angle = (2f * MathF.PI * turn) + shape.Between(-0.1f, 0.1f) + jitter.Between(-0.09f, 0.09f);
            // Place dans l'épaisseur de la couronne : au milieu, le tas est le plus haut.
            var across = shape.Between(-1f, 1f);
            var lift = HeapHeight * MathF.Sqrt(Math.Max(0f, 1f - (across * across))) * shape.Between(0.25f, 1f);
            across = Math.Clamp(across + jitter.Between(-0.12f, 0.12f), -1f, 1f);
            var radius = RingRadius + (across * RingWidth);
            var turned = (angle * 180f / MathF.PI) + shape.Between(-70f, 70f) + jitter.Between(-18f, 18f);
            var scale = LeafScale * shape.Between(0.8f, 1.12f) * jitter.Between(0.95f, 1.05f);
            leaves.Add(new Leaf(
                radius * MathF.Cos(angle), radius * MathF.Sin(angle) * RingSquash, lift, turned, scale, i % 2,
                ShadeAtGround + ((1f - ShadeAtGround) * (lift / HeapHeight))));
        }

        if (kind == LeafHeapKind.BlownRing)
        {
            for (var i = 0; i < BlownLeaves; i++)
            {
                var angle = (2f * MathF.PI * i / BlownLeaves) + shape.Between(-0.2f, 0.2f) + jitter.Between(-0.12f, 0.12f);
                var radius = RingRadius + RingWidth + shape.Between(10f, 34f);
                var turned = shape.Between(0f, 360f) + jitter.Between(-25f, 25f);
                var scale = LeafScale * shape.Between(0.65f, 0.85f);
                leaves.Add(new Leaf(
                    radius * MathF.Cos(angle), radius * MathF.Sin(angle) * RingSquash, 0f, turned, scale, i % 2,
                    ShadeAtGround + ((1f - ShadeAtGround) * BlownShade)));
            }
        }

        // Du fond vers l'avant ; à même distance, les plus basses d'abord.
        leaves.Sort((a, b) => a.Y != b.Y ? b.Y.CompareTo(a.Y) : a.Lift.CompareTo(b.Lift));
        return leaves;
    }

    // Pas de réseau (0 à 65535) de cette coordonnée.
    private static int NetworkStep(float value, bool sentFromHere)
    {
        var steps = Math.Clamp((value - NetworkMin) / NetworkSpan, 0f, 1f) * NetworkSteps;
        return sentFromHere ? (int)MathF.Floor(steps) : (int)MathF.Round(steps);
    }

    // Mélange de bits (fin de MurmurHash3) : deux cases voisines donnent des graines sans rapport.
    private static uint Mix(uint value)
    {
        value ^= value >> 16;
        value *= 0x85EBCA6Bu;
        value ^= value >> 13;
        value *= 0xC2B2AE35u;
        value ^= value >> 16;
        return value;
    }

    /// <summary>
    /// Suite de nombres au hasard, la même partout pour une même graine (générateur « mulberry32 »,
    /// calculs sur 32 bits seulement).
    /// </summary>
    private struct Dice
    {
        private uint _state;

        public Dice(uint seed) => _state = seed;

        public float Between(float min, float max)
        {
            _state += 0x6D2B79F5u;
            var value = _state;
            value = (value ^ (value >> 15)) * (value | 1u);
            value ^= value + ((value ^ (value >> 7)) * (value | 61u));
            value ^= value >> 14;
            // 24 bits : tous les nombres obtenus s'écrivent exactement en simple précision.
            return min + ((max - min) * ((value >> 8) / 16777216f));
        }
    }
}
