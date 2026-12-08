using System;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>Couleur d'un nom posé sur fond blanc. Logique pure, testée hors du jeu.</summary>
public static class NamePanelRules
{
    /// <summary>Contraste voulu entre le nom et le blanc : le seuil usuel pour un texte de grande taille.</summary>
    public const double MinContrast = 3.0;

    /// <summary>
    /// La même couleur si elle se lit sur du blanc, sinon la même teinte, assombrie juste ce qu'il
    /// faut (jaune du Shérif, blanc de « Page suivante »…). Composantes de 0 à 1.
    /// </summary>
    public static (float R, float G, float B) ReadableOnWhite(float r, float g, float b)
    {
        var factor = 1f;
        while (factor > 0f && ContrastWithWhite(r * factor, g * factor, b * factor) < MinContrast) factor -= 0.02f;

        factor = Math.Max(0f, factor);
        return (r * factor, g * factor, b * factor);
    }

    /// <summary>Contraste avec le blanc, de 1 (blanc) à 21 (noir), selon la formule du W3C.</summary>
    public static double ContrastWithWhite(float r, float g, float b) =>
        1.05 / ((0.2126 * Linear(r)) + (0.7152 * Linear(g)) + (0.0722 * Linear(b)) + 0.05);

    private static double Linear(float value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
}
