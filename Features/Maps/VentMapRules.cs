using System;

namespace ProjetMogus.Features.Maps;

/// <summary>Qui voit les évents sur la carte du jeu et sur la table d'administration.</summary>
public enum VentMapVisibility
{
    Hidden = 0,
    Impostors = 1,
    Everyone = 2,
}

/// <summary>Ce que montre la carte du joueur au moment où elle s'ouvre.</summary>
public enum VentMapView
{
    /// <summary>La carte ouverte par la touche Carte.</summary>
    Normal,

    /// <summary>La carte de sabotage d'un imposteur.</summary>
    Sabotage,

    /// <summary>La table d'administration : la même carte, avec les joueurs comptés par salle.</summary>
    AdminTable,

    /// <summary>Tout autre affichage que le jeu ajouterait.</summary>
    Other,
}

/// <summary>
/// Règles du réglage « Évents sur la carte » : sur quel affichage et pour qui les évents sont
/// dessinés, et à quelle profondeur. Depuis le 25 décembre 2026 (demande de l'utilisateur), le
/// réglage vaut aussi pour la table d'administration des cartes qui en ont une.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class VentMapRules
{
    /// <summary>Profondeur des évents : juste derrière le repère du joueur (-1), devant le dessin de la carte (0).</summary>
    public const float MarkerDepth = -0.9f;

    /// <summary>Écart gardé derrière les personnages de la table, quand ils sont plus loin que prévu.</summary>
    public const float BehindIcons = 0.1f;

    /// <summary>Raison de ne pas dessiner les évents, ou null s'il faut les dessiner.</summary>
    public static string? WhyHidden(VentMapVisibility setting, VentMapView view, bool viewerIsImpostor)
    {
        if (view == VentMapView.Other) return "affichage inconnu de la carte";

        return setting switch
        {
            VentMapVisibility.Everyone => null,
            VentMapVisibility.Impostors => viewerIsImpostor ? null : "réglage « imposteurs seulement » et le joueur n'est pas imposteur",
            _ => "réglage « masqués »",
        };
    }

    /// <summary>
    /// Profondeur des évents sur cet affichage (plus petit = plus près de l'œil). Sur la table
    /// d'administration, les évents restent derrière les personnages comptés : si le personnage
    /// le plus éloigné est plus loin que la profondeur habituelle, les évents reculent juste
    /// derrière lui. Ailleurs, ou si la table n'a pas de compteur, la profondeur habituelle.
    /// </summary>
    public static float Depth(VentMapView view, float? farthestIconDepth)
    {
        if (view != VentMapView.AdminTable || farthestIconDepth == null) return MarkerDepth;

        return Math.Max(MarkerDepth, farthestIconDepth.Value + BehindIcons);
    }

    /// <summary>Nom de l'affichage, pour le journal.</summary>
    public static string Name(VentMapView view) => view switch
    {
        VentMapView.Normal => "carte normale",
        VentMapView.Sabotage => "carte de sabotage",
        VentMapView.AdminTable => "table d'administration",
        _ => "carte d'un autre genre",
    };
}
