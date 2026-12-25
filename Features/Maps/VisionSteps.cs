using System;
using System.Globalization;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Crans de la vision (équipiers et imposteurs). Le jeu règle la vision par 0,25 ; demande de
/// l'utilisateur du 25 décembre 2026 : sur The Skeld, 0,25 est trop peu et 0,5 trop, il faut
/// pouvoir régler par 0,125. Vaut pour les réglages de vision par carte du mod et pour les deux
/// réglages de vision du jeu. Les bornes ne changent pas : toute valeur déjà réglée par 0,25
/// reste sur la nouvelle grille.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class VisionSteps
{
    /// <summary>Cran de la vision.</summary>
    public const float Step = 0.125f;

    /// <summary>Cran du jeu, avant le changement.</summary>
    public const float GameStep = 0.25f;

    /// <summary>
    /// Affichage : deux décimales comme le jeu, une troisième seulement quand il en faut une
    /// (0,375), pour que les valeurs par 0,25 se lisent comme avant.
    /// </summary>
    public const string Format = "0.00#";

    /// <summary>Texte d'une valeur de vision, pour le journal.</summary>
    public static string Show(float value) => value.ToString(Format, CultureInfo.InvariantCulture);

    /// <summary>Vrai si cette valeur s'atteint depuis la borne basse par crans entiers.</summary>
    public static bool OnGrid(float value, float min)
    {
        var steps = (value - min) / Step;
        return steps >= -0.0001f && MathF.Abs(steps - MathF.Round(steps)) < 0.0001f;
    }
}
