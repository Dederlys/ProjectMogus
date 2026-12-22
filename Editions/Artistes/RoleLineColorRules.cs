using System;

namespace ProjetMogus.Editions.Artistes;

/// <summary>
/// Couleurs des lignes de l'écran des rôles dans la version artistes (choix de l'utilisateur,
/// 22 décembre 2026, variante « A2 » de docs/propositions/menu-roles-lignes-assombries.png).
/// </summary>
/// <remarks>
/// Beaucoup d'icônes d'artistes ont la couleur de leur rôle, donc celle de la ligne qui les
/// porte : on n'en voyait plus que le trait noir. La ligne est assombrie juste ce qu'il faut pour
/// que l'icône s'en détache, et le nom du rôle passe presque au blanc pour rester lisible dessus.
/// La couleur du rôle elle-même ne change pas : elle sert ailleurs (noms, intro, panneau du rôle).
/// </remarks>
public static class RoleLineColorRules
{
    /// <summary>Luminance la plus forte d'une ligne (échelle des règles d'accessibilité du web, de 0 à 1).</summary>
    public const float MaxLuminance = 0.085f;

    /// <summary>
    /// Limite plus basse pour un bleu saturé : il compte peu dans la luminance et resterait vif
    /// (l'Ingénieur, dont l'icône bleue disparaissait sur sa ligne).
    /// </summary>
    public const float SaturatedBlueMaxLuminance = 0.045f;

    /// <summary>Part de blanc dans le nom du rôle et la roue dentée ; le reste est la couleur du rôle.</summary>
    public const float TextWhiteShare = 0.88f;

    // L'assombrissement se choisit au centième : assez fin pour l'œil, et le même calcul partout.
    private const int Steps = 100;

    /// <summary>Luminance relative d'une couleur (composantes de 0 à 1), selon les règles d'accessibilité du web.</summary>
    public static float Luminance(float red, float green, float blue) =>
        (0.2126f * Linear(red)) + (0.7152f * Linear(green)) + (0.0722f * Linear(blue));

    /// <summary>
    /// Facteur par lequel multiplier la couleur du rôle pour faire le fond de sa ligne : le plus
    /// grand, au centième, qui amène la luminance sous la limite. 1 si elle y est déjà.
    /// </summary>
    public static float LineFactor(float red, float green, float blue, float maxLuminance)
    {
        for (var step = Steps; step > 0; step--)
        {
            var factor = step / (float)Steps;
            if (Luminance(red * factor, green * factor, blue * factor) <= maxLuminance) return factor;
        }

        return 0f;
    }

    /// <summary>Fond de la ligne d'un rôle de cette couleur.</summary>
    public static (float Red, float Green, float Blue) Line(float red, float green, float blue, float maxLuminance)
    {
        var factor = LineFactor(red, green, blue, maxLuminance);
        return (red * factor, green * factor, blue * factor);
    }

    /// <summary>Couleur du nom du rôle et de la roue dentée sur cette ligne : presque blanche, avec une pointe de la couleur du rôle.</summary>
    public static (float Red, float Green, float Blue) Text(float red, float green, float blue) =>
        (Mix(red), Mix(green), Mix(blue));

    private static float Mix(float component) => TextWhiteShare + ((1f - TextWhiteShare) * component);

    private static float Linear(float component) =>
        component <= 0.04045f ? component / 12.92f : MathF.Pow((component + 0.055f) / 1.055f, 2.4f);
}
