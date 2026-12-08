using System;

namespace ProjetMogus.Features.Tasks;

/// <summary>
/// Endroit où un joueur se place sur le scanner de l'infirmerie quand l'option « position
/// aléatoire » est active : un point tiré au hasard autour de l'emplacement habituel, au lieu
/// de cet emplacement exact. Logique pure, sans dépendance au jeu : testée par
/// tests/ProjetMogus.Tests.
/// </summary>
public static class ScanSpot
{
    /// <summary>Écart maximal vers la gauche ou la droite, en unités du jeu.</summary>
    public const float RadiusX = 0.32f;

    /// <summary>Écart maximal vers le haut ou le bas : plus petit, le scanner est vu de biais.</summary>
    public const float RadiusY = 0.20f;

    /// <summary>
    /// Écart à ajouter à l'emplacement habituel : un point pris uniformément dans une ellipse
    /// de demi-axes <paramref name="radiusX"/> et <paramref name="radiusY"/>.
    /// </summary>
    public static (float X, float Y) Pick(Random random, float radiusX, float radiusY)
    {
        var angle = random.NextDouble() * 2 * Math.PI;
        // Racine carrée : sans elle, les points se tasseraient près du centre.
        var distance = Math.Sqrt(random.NextDouble());
        return ((float)(Math.Cos(angle) * distance * radiusX), (float)(Math.Sin(angle) * distance * radiusY));
    }
}
