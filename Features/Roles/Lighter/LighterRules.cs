using System;

namespace ProjetMogus.Features.Roles.Lighter;

/// <summary>
/// Règles de l'Éclaireur, d'après Better Other Roles (voir docs/regles-roles-bor.md) : il voit
/// plus loin que les autres quand les lumières sont allumées, et moins mal quand elles sont
/// éteintes. Écart voulu : pas de lampe torche, seulement le rayon de vision. Comme dans Better
/// Other Roles, ce rayon ne dépend que des deux réglages du rôle, pas de la vision des équipiers.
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
    /// ligne droite entre le réglage « lumières éteintes » (niveau 0) et « lumières allumées »
    /// (niveau 1). Les deux réglages se lisent comme la vision des équipiers du jeu : x1,00 est
    /// le rayon maximal de la carte.
    /// </summary>
    /// <remarks>
    /// La vision des équipiers du salon n'entre pas dans le calcul (décision de l'utilisateur le
    /// 12 décembre 2026 : « Contente toi d'appliquer les réglages de vision du rôle. Si les
    /// réglages sont mal faits c'est de notre faute »). La 0.1.7 la multipliait, après le retour
    /// d'Asthmatix du 10 décembre (Éclaireur à 7,5 contre 11,25 pour les équipiers) : avec une
    /// vision des équipiers à x0,50, un réglage à x1,00 ne donnait alors aucun avantage. C'est à
    /// l'hôte de régler l'Éclaireur au-dessus de la vision des équipiers.
    /// </remarks>
    public static float Radius(float mapMaxRadius, float lightsLevel, float lightsOnMultiplier, float lightsOffMultiplier)
    {
        var level = Math.Clamp(lightsLevel, 0f, 1f);
        return mapMaxRadius * (lightsOffMultiplier + ((lightsOnMultiplier - lightsOffMultiplier) * level));
    }

    /// <summary>Vrai si le postfix de l'Éclaireur s'applique : l'Éclaireur est vivant.</summary>
    public static bool Applies(bool isLighter, bool isDead) => isLighter && !isDead;
}
