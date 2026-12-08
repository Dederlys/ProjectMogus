using System;

namespace ProjetMogus.Features.Roles.Lighter;

/// <summary>
/// Règles de l'Éclaireur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il voit
/// plus loin que les autres quand les lumières sont allumées, et moins mal quand elles sont
/// éteintes. Écart voulu : pas de lampe torche, seulement le rayon de vision.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class LighterRules
{
    /// <summary>
    /// Niveau des lumières entre 0 (éteintes) et 1 (allumées) : celui de l'interrupteur du système
    /// électrique, baissé par une coupure du Farceur (noir de 0 à 1 ; à 1, lumières éteintes).
    /// </summary>
    public static float LightsLevel(float switchLevel, float tricksterDarkness) =>
        Math.Clamp(switchLevel, 0f, 1f) * (1f - Math.Clamp(tricksterDarkness, 0f, 1f));

    /// <summary>
    /// Rayon de vision de l'Éclaireur : le rayon maximal de la carte multiplié par un mélange en
    /// ligne droite entre le multiplicateur « lumières éteintes » (niveau 0) et « lumières
    /// allumées » (niveau 1). Le réglage de vision des équipiers n'entre pas dans ce calcul.
    /// </summary>
    public static float Radius(float mapMaxRadius, float lightsLevel, float lightsOnMultiplier, float lightsOffMultiplier)
    {
        var level = Math.Clamp(lightsLevel, 0f, 1f);
        return mapMaxRadius * (lightsOffMultiplier + ((lightsOnMultiplier - lightsOffMultiplier) * level));
    }

    /// <summary>Vrai si le postfix de l'Éclaireur s'applique : l'Éclaireur est vivant.</summary>
    public static bool Applies(bool isLighter, bool isDead) => isLighter && !isDead;
}
