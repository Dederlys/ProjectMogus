using System;
using System.Collections.Generic;
using ProjetMogus.Features.Maps;

namespace ProjetMogus.Tests;

/// <summary>Réglage « Évents sur la carte » : pour qui, sur quel affichage (table d'administration comprise), à quelle profondeur.</summary>
public static class VentMapRulesTests
{
    private static readonly VentMapView[] Shown = { VentMapView.Normal, VentMapView.Sabotage, VentMapView.AdminTable };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Évents sur la carte : « tout le monde » les montre sur la carte, la carte de sabotage et la table d'administration", EveryoneSeesThemEverywhere));
        tests.Add(("Évents sur la carte : « imposteurs seulement » les montre aux imposteurs, table d'administration comprise", ImpostorsOnly));
        tests.Add(("Évents sur la carte : « masqués » ne les montre nulle part", HiddenEverywhere));
        tests.Add(("Évents sur la carte : rien sur un affichage inconnu, quel que soit le réglage", UnknownViewShowsNothing));
        tests.Add(("Évents sur la carte : chaque refus dit pourquoi", RefusalsSayWhy));
        tests.Add(("Évents sur la table d'administration : derrière les personnages comptés", BehindCountedPlayers));
        tests.Add(("Évents sur la carte : la profondeur habituelle hors de la table ou sans compteur", UsualDepthElsewhere));
    }

    private static void EveryoneSeesThemEverywhere()
    {
        foreach (var view in Shown)
        {
            Check.True(VentMapRules.WhyHidden(VentMapVisibility.Everyone, view, viewerIsImpostor: false) == null, $"Équipier, {VentMapRules.Name(view)}");
            Check.True(VentMapRules.WhyHidden(VentMapVisibility.Everyone, view, viewerIsImpostor: true) == null, $"Imposteur, {VentMapRules.Name(view)}");
        }
    }

    private static void ImpostorsOnly()
    {
        foreach (var view in Shown)
        {
            Check.True(VentMapRules.WhyHidden(VentMapVisibility.Impostors, view, viewerIsImpostor: true) == null, $"Imposteur, {VentMapRules.Name(view)}");
            Check.True(VentMapRules.WhyHidden(VentMapVisibility.Impostors, view, viewerIsImpostor: false) != null, $"Équipier, {VentMapRules.Name(view)}");
        }
    }

    private static void HiddenEverywhere()
    {
        foreach (var view in Shown)
        {
            Check.True(VentMapRules.WhyHidden(VentMapVisibility.Hidden, view, viewerIsImpostor: true) != null, $"Imposteur, {VentMapRules.Name(view)}");
            Check.True(VentMapRules.WhyHidden(VentMapVisibility.Hidden, view, viewerIsImpostor: false) != null, $"Équipier, {VentMapRules.Name(view)}");
        }
    }

    private static void UnknownViewShowsNothing()
    {
        foreach (var setting in new[] { VentMapVisibility.Hidden, VentMapVisibility.Impostors, VentMapVisibility.Everyone })
        {
            Check.True(VentMapRules.WhyHidden(setting, VentMapView.Other, viewerIsImpostor: true) != null, $"Réglage {setting}");
        }
    }

    private static void RefusalsSayWhy()
    {
        Check.Equal("réglage « masqués »", VentMapRules.WhyHidden(VentMapVisibility.Hidden, VentMapView.AdminTable, true), "Masqués");
        Check.Equal(
            "réglage « imposteurs seulement » et le joueur n'est pas imposteur",
            VentMapRules.WhyHidden(VentMapVisibility.Impostors, VentMapView.AdminTable, false),
            "Imposteurs seulement, équipier");
        Check.Equal("affichage inconnu de la carte", VentMapRules.WhyHidden(VentMapVisibility.Everyone, VentMapView.Other, true), "Affichage inconnu");
    }

    private static void BehindCountedPlayers()
    {
        // Cas attendu : les personnages sont une unité devant le dessin, les évents ne bougent pas.
        Check.Equal(VentMapRules.MarkerDepth, VentMapRules.Depth(VentMapView.AdminTable, -1f), "Personnages à -1");
        Check.Equal(VentMapRules.MarkerDepth, VentMapRules.Depth(VentMapView.AdminTable, -3f), "Personnages bien plus près de l'œil");

        // Personnages plus loin que prévu : les évents reculent juste derrière eux.
        var depth = VentMapRules.Depth(VentMapView.AdminTable, -0.5f);
        Check.True(depth > -0.5f, "Évents derrière des personnages à -0,5");
        Check.True(Math.Abs(depth - (-0.5f + VentMapRules.BehindIcons)) < 0.0001f, "Juste derrière eux");
    }

    private static void UsualDepthElsewhere()
    {
        Check.Equal(VentMapRules.MarkerDepth, VentMapRules.Depth(VentMapView.Normal, -0.5f), "Carte normale");
        Check.Equal(VentMapRules.MarkerDepth, VentMapRules.Depth(VentMapView.Sabotage, -0.5f), "Carte de sabotage");
        Check.Equal(VentMapRules.MarkerDepth, VentMapRules.Depth(VentMapView.AdminTable, null), "Table sans compteur");
    }
}
