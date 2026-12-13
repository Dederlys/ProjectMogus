using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Trickster;

namespace ProjetMogus.Tests;

/// <summary>Farceur : pose des boîtes, conversion en évents, qui les voit et les emprunte, lumières coupées.</summary>
public static class TricksterRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Farceur : pose trois boîtes, qui deviennent des évents en boucle à la fin de la réunion suivante", Boxes));
        tests.Add(("Farceur : boîtes vues de lui seul avant conversion, évents utilisables par lui seul", SeeAndUse));
        tests.Add(("Farceur : lumières coupées après conversion ; les imposteurs et les morts gardent leur vue", Lights));
        tests.Add(("Farceur : « Boîte » disparaît à la dernière boîte, « Lumières » vient après conversion, jamais les deux", OneButton));
        tests.Add(("Farceur : évent de boîte à portée sans regarder les murs ; désigné au bouton si le jeu ne propose rien", BoxVentReach));
        tests.Add(("Farceur : lumières coupées une seule fois par partie", LightsOnce));
        tests.Add(("Farceur : le noir vient et repart progressivement, plus vite qu'une panne du jeu", LightsFade));
    }

    private static void Boxes()
    {
        Check.True(TricksterRules.CanPlace(placed: 0, canMove: true, inVent: false), "Première boîte");
        Check.True(TricksterRules.CanPlace(placed: 2, canMove: true, inVent: false), "Troisième boîte");
        Check.True(!TricksterRules.CanPlace(placed: 3, canMove: true, inVent: false), "Toutes posées");
        Check.True(!TricksterRules.CanPlace(0, canMove: false, false), "Ne peut pas bouger");
        Check.True(!TricksterRules.CanPlace(0, true, inVent: true), "Dans un évent");

        Check.True(TricksterRules.AcceptsBox(senderIsTrickster: true, senderAlive: true, placed: 2, inMeeting: false), "Boîte retenue");
        Check.True(!TricksterRules.AcceptsBox(senderIsTrickster: false, true, 0, false), "Pas le Farceur");
        Check.True(!TricksterRules.AcceptsBox(true, senderAlive: false, 0, false), "Farceur mort");
        Check.True(!TricksterRules.AcceptsBox(true, true, placed: 3, false), "Quatrième boîte refusée");
        Check.True(!TricksterRules.AcceptsBox(true, true, 0, inMeeting: true), "En réunion");

        Check.True(!TricksterRules.ConvertsAtMeetingEnd(placed: 2, alreadyConverted: false), "Deux boîtes : pas encore");
        Check.True(TricksterRules.ConvertsAtMeetingEnd(placed: 3, alreadyConverted: false), "Trois boîtes : conversion");
        Check.True(!TricksterRules.ConvertsAtMeetingEnd(placed: 3, alreadyConverted: true), "Déjà converties : une seule fois");

        Check.Equal((1, 2), TricksterRules.Links(index: 0, count: 3), "Première boîte : vers la deuxième et la troisième");
        Check.Equal((2, 0), TricksterRules.Links(index: 1, count: 3), "Deuxième : vers la troisième et la première");
        Check.Equal((0, 1), TricksterRules.Links(index: 2, count: 3), "Troisième : vers la première et la deuxième");
    }

    private static void SeeAndUse()
    {
        Check.Equal(0f, TricksterRules.BoxOpacity(viewerIsTrickster: false, viewerIsDead: false, converted: false), "Avant conversion : les autres ne voient rien");
        Check.Equal(0.6f, TricksterRules.BoxOpacity(viewerIsTrickster: true, viewerIsDead: false, converted: false), "Le Farceur voit ses boîtes");
        Check.Equal(0.6f, TricksterRules.BoxOpacity(viewerIsTrickster: false, viewerIsDead: true, converted: false), "Les fantômes aussi");
        Check.Equal(1f, TricksterRules.BoxOpacity(viewerIsTrickster: false, viewerIsDead: false, converted: true), "Après conversion : tout le monde");
        Check.True(TricksterRules.ShowsBoxesOnMap(viewerIsTrickster: true, placed: 1), "Sur la carte du Farceur dès la première boîte");
        Check.True(!TricksterRules.ShowsBoxesOnMap(viewerIsTrickster: true, placed: 0), "Aucune boîte posée : rien sur la carte");
        Check.True(!TricksterRules.ShowsBoxesOnMap(viewerIsTrickster: false, placed: 3), "Jamais sur la carte d'un autre joueur");
        Check.True(TricksterRules.CanUseBoxVent(isTrickster: true), "Le Farceur emprunte ses évents");
        Check.True(!TricksterRules.CanUseBoxVent(isTrickster: false), "Personne d'autre, même imposteur");
    }

    private static void Lights()
    {
        Check.True(!TricksterRules.CanCutLights(converted: false, alreadyUsed: false, canMove: true), "Boîtes pas encore converties");
        Check.True(TricksterRules.CanCutLights(converted: true, alreadyUsed: false, canMove: true), "Après conversion");
        Check.True(!TricksterRules.CanCutLights(converted: true, alreadyUsed: false, canMove: false), "Ne peut pas bouger");

        Check.True(TricksterRules.InTheDark(darkness: 1f, playerIsImpostor: false, playerIsDead: false), "Équipier vivant pendant la coupure");
        Check.True(!TricksterRules.InTheDark(darkness: 0f, false, false), "Coupure finie");
        Check.True(!TricksterRules.InTheDark(1f, playerIsImpostor: true, false), "Imposteur : garde sa vue");
        Check.True(!TricksterRules.InTheDark(1f, false, playerIsDead: true), "Fantôme : garde sa vue");

        Check.True(TricksterRules.LowersVisionToMinimum(1f, playerIsImpostor: false, playerIsDead: false, playerIsLighter: false), "Équipier ordinaire : vision au minimum");
        Check.True(!TricksterRules.LowersVisionToMinimum(1f, false, false, playerIsLighter: true), "Éclaireur : laissé à son propre calcul");
        Check.True(!TricksterRules.LowersVisionToMinimum(0f, false, false, false), "Coupure finie");
        Check.True(!TricksterRules.LowersVisionToMinimum(1f, true, false, false), "Imposteur : garde sa vue");
    }

    private static void OneButton()
    {
        Check.True(TricksterRules.ShowsBoxButton(isTrickster: true, placed: 0), "Aucune boîte posée : « Boîte »");
        Check.True(TricksterRules.ShowsBoxButton(isTrickster: true, placed: 2), "Il en reste une à poser : « Boîte »");
        Check.True(!TricksterRules.ShowsBoxButton(isTrickster: true, placed: 3), "Dernière boîte posée : « Boîte » disparaît tout de suite");
        Check.True(!TricksterRules.ShowsLightsButton(isTrickster: true, converted: false), "Avant conversion : pas « Lumières » (aucun bouton entre la dernière boîte et la réunion)");
        Check.True(TricksterRules.ShowsLightsButton(isTrickster: true, converted: true), "Après conversion : « Lumières »");
        Check.True(!TricksterRules.ShowsBoxButton(false, 0) && !TricksterRules.ShowsLightsButton(false, true), "Autre rôle : aucun des deux");
    }

    private static void BoxVentReach()
    {
        Check.True(TricksterRules.ReachesBoxVent(couldUse: true, distance: 0.3f, usableDistance: 0.75f), "À portée");
        Check.True(TricksterRules.ReachesBoxVent(true, 0.75f, 0.75f), "Juste à la distance d'usage");
        Check.True(!TricksterRules.ReachesBoxVent(true, 0.8f, 0.75f), "Trop loin");
        Check.True(!TricksterRules.ReachesBoxVent(couldUse: false, 0f, 0.75f), "Ne peut pas emprunter d'évent (mort, immobilisé)");

        Check.True(TricksterRules.TakesVentTarget(boxVentInReach: true, gameHasVentTarget: false), "Le jeu ne propose rien : le mod désigne la boîte");
        Check.True(!TricksterRules.TakesVentTarget(true, gameHasVentTarget: true), "Le jeu propose déjà un évent : on le laisse");
        Check.True(!TricksterRules.TakesVentTarget(boxVentInReach: false, false), "Aucune boîte à portée");
    }

    private static void LightsOnce()
    {
        Check.True(!TricksterRules.CanCutLights(converted: true, alreadyUsed: true, canMove: true), "Bouton : déjà coupées");
        Check.True(TricksterRules.AcceptsLights(senderIsTrickster: true, converted: true, alreadyUsed: false), "Première coupure retenue");
        Check.True(!TricksterRules.AcceptsLights(true, true, alreadyUsed: true), "Seconde coupure refusée, rôle volé compris");
        Check.True(!TricksterRules.AcceptsLights(senderIsTrickster: false, true, false), "Pas le Farceur");
        Check.True(!TricksterRules.AcceptsLights(true, converted: false, false), "Boîtes pas converties");
    }

    private static void LightsFade()
    {
        const float duration = 10f;
        const float fade = TricksterRules.LightsFade;
        Check.True(fade is > 0f and < 2.5f, "Plus rapide qu'une panne du jeu");
        Check.Near(0f, TricksterRules.Darkness(0f, duration), 0.001, "Au clic : vue normale");
        Check.Near(0.5f, TricksterRules.Darkness(fade / 2f, duration), 0.001, "À mi-chemin");
        Check.Near(1f, TricksterRules.Darkness(fade, duration), 0.001, "Noir complet");
        Check.Near(1f, TricksterRules.Darkness(duration, duration), 0.001, "Encore noir à la fin de la durée");
        Check.Near(0.5f, TricksterRules.Darkness(duration + (fade / 2f), duration), 0.001, "Retour à mi-chemin");
        Check.Near(0f, TricksterRules.Darkness(duration + fade, duration), 0.001, "Lumière revenue");
        Check.Near(0f, TricksterRules.Darkness(100f, duration), 0.001, "Bien après");
        Check.Near(1f, TricksterRules.Darkness(1f, 1f), 0.001, "Durée la plus courte (1 s) : le noir complet est atteint");

        Check.Near(5f, TricksterRules.DimmedRadius(5f, 1f, 0f), 0.001, "Vue normale");
        Check.Near(3f, TricksterRules.DimmedRadius(5f, 1f, 0.5f), 0.001, "Vue à mi-chemin");
        Check.Near(1f, TricksterRules.DimmedRadius(5f, 1f, 1f), 0.001, "Vue minimale");
        Check.Near(0.8f, TricksterRules.DimmedRadius(0.8f, 1f, 1f), 0.001, "Déjà plus bas (panne du jeu) : jamais augmentée");
    }
}
