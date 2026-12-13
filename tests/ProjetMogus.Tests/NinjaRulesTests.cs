using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Ninja;

namespace ProjetMogus.Tests;

/// <summary>Ninja : marquage, assassinat, invisibilité selon qui regarde, couleur de la trace.</summary>
public static class NinjaRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Ninja : 5 s après un marquage, le délai réglé après une tentative", ButtonCooldown));
        tests.Add(("Ninja : ne marque qu'un vivant, pas un imposteur, hors d'un évent", WhoCanBeMarked));
        tests.Add(("Ninja : une cible déjà morte fait échouer l'assassinat", StrikeResult));
        tests.Add(("Ninja : flèche pour le Ninja seul, vivant, hors réunion, si le réglage l'autorise", ArrowVisibility));
        tests.Add(("Ninja : invisible pour les vivants des autres camps, deviné par imposteurs et fantômes", InvisibilityByViewer));
        tests.Add(("Ninja : couleurs claires et sombres des joueurs", LightAndDarkColors));
        tests.Add(("Ninja : la trace part du blanc ou du noir, vire au vert, s'efface la dernière seconde", TraceColor));
    }

    private static void ButtonCooldown()
    {
        Check.Near(5, NinjaRules.ButtonCooldown(hasMark: true, markCooldown: 30), 0.001, "Marque posée : 5 s avant d'assassiner");
        Check.Near(30, NinjaRules.ButtonCooldown(hasMark: false, markCooldown: 30), 0.001, "Sans marque : délai de marquage");
    }

    private static void WhoCanBeMarked()
    {
        Check.True(NinjaRules.CanMark(targetIsAlive: true, targetIsImpostor: false, targetInVent: false), "Équipier vivant");
        Check.True(!NinjaRules.CanMark(targetIsAlive: false, targetIsImpostor: false, targetInVent: false), "Mort");
        Check.True(!NinjaRules.CanMark(targetIsAlive: true, targetIsImpostor: true, targetInVent: false), "Imposteur");
        Check.True(!NinjaRules.CanMark(targetIsAlive: true, targetIsImpostor: false, targetInVent: true), "Dans un évent");
    }

    private static void ArrowVisibility()
    {
        Check.True(NinjaRules.ShowsArrow(optionOn: true, localIsNinja: true, localIsAlive: true, inMeeting: false), "Ninja vivant, hors réunion, réglage actif");
        Check.True(!NinjaRules.ShowsArrow(optionOn: false, localIsNinja: true, localIsAlive: true, inMeeting: false), "Réglage coupé");
        Check.True(!NinjaRules.ShowsArrow(optionOn: true, localIsNinja: false, localIsAlive: true, inMeeting: false), "Un autre joueur ne la voit jamais");
        Check.True(!NinjaRules.ShowsArrow(optionOn: true, localIsNinja: true, localIsAlive: false, inMeeting: false), "Ninja mort");
        Check.True(!NinjaRules.ShowsArrow(optionOn: true, localIsNinja: true, localIsAlive: true, inMeeting: true), "En réunion");
    }

    private static void StrikeResult()
    {
        Check.Equal(NinjaStrike.Kill, NinjaRules.Strike(targetIsAlive: true, targetIsShielded: false), "Cible vivante");
        Check.Equal(NinjaStrike.TargetGone, NinjaRules.Strike(targetIsAlive: false, targetIsShielded: false), "Cible déjà morte");
        Check.Equal(NinjaStrike.Shielded, NinjaRules.Strike(targetIsAlive: true, targetIsShielded: true), "Cible sous le bouclier du Médecin");
        Check.Equal(NinjaStrike.TargetGone, NinjaRules.Strike(targetIsAlive: false, targetIsShielded: true), "Morte et protégée : morte d'abord");
        Check.True(NinjaRules.LeavesTraces(NinjaStrike.Kill), "Assassinat réussi : traces, invisibilité, téléportation");
        Check.True(!NinjaRules.LeavesTraces(NinjaStrike.Shielded), "Arrêté par le bouclier : rien à voir, la cible ne doit pas savoir qu'un Ninja l'a visée");
        Check.True(!NinjaRules.LeavesTraces(NinjaStrike.TargetGone), "Cible déjà morte : rien");
    }

    private static void InvisibilityByViewer()
    {
        Check.Near(0, NinjaRules.InvisibleAlpha(viewerIsImpostor: false, viewerIsDead: false), 0.001, "Équipier vivant");
        Check.Near(0.1, NinjaRules.InvisibleAlpha(viewerIsImpostor: true, viewerIsDead: false), 0.001, "Imposteur vivant");
        Check.Near(0.1, NinjaRules.InvisibleAlpha(viewerIsImpostor: false, viewerIsDead: true), 0.001, "Fantôme d'équipier");
    }

    private static void LightAndDarkColors()
    {
        // Couleurs du jeu : blanc, jaune, rose, cyan sont claires ; rouge, bleu, noir, violet sont sombres.
        Check.True(NinjaRules.IsLightColor(215, 225, 241), "Blanc");
        Check.True(NinjaRules.IsLightColor(246, 246, 87), "Jaune");
        Check.True(NinjaRules.IsLightColor(238, 84, 187), "Rose");
        Check.True(NinjaRules.IsLightColor(56, 254, 219), "Cyan");
        Check.True(!NinjaRules.IsLightColor(197, 17, 17), "Rouge");
        Check.True(!NinjaRules.IsLightColor(19, 46, 209), "Bleu");
        Check.True(!NinjaRules.IsLightColor(63, 71, 78), "Noir");
        Check.True(!NinjaRules.IsLightColor(107, 47, 187), "Violet");
    }

    private static void TraceColor()
    {
        var lightStart = NinjaRules.TraceColor(light: true, elapsed: 0, duration: 5, colorFade: 2);
        Check.Near(1, lightStart.Red, 0.001, "Claire, au départ : blanc (rouge)");
        Check.Near(1, lightStart.Green, 0.001, "Claire, au départ : blanc (vert)");
        Check.Near(1, lightStart.Alpha, 0.001, "Au départ : opaque");

        var darkStart = NinjaRules.TraceColor(light: false, elapsed: 0, duration: 5, colorFade: 2);
        Check.Near(0, darkStart.Red, 0.001, "Sombre, au départ : noir (rouge)");
        Check.Near(0, darkStart.Green, 0.001, "Sombre, au départ : noir (vert)");

        var halfway = NinjaRules.TraceColor(light: true, elapsed: 1, duration: 5, colorFade: 2);
        Check.Near(0.5, halfway.Red, 0.001, "À mi-chemin du vert : rouge à moitié");
        Check.Near(1, halfway.Green, 0.001, "À mi-chemin du vert : vert plein");

        var green = NinjaRules.TraceColor(light: false, elapsed: 3, duration: 5, colorFade: 2);
        Check.Near(0, green.Red, 0.001, "Verte : plus de rouge");
        Check.Near(1, green.Green, 0.001, "Verte : vert plein");
        Check.Near(0, green.Blue, 0.001, "Verte : plus de bleu");
        Check.Near(1, green.Alpha, 0.001, "Avant la dernière seconde : opaque");

        Check.Near(0.5, NinjaRules.TraceColor(true, 4.5f, 5, 2).Alpha, 0.001, "Dernière seconde : à moitié effacée");
        Check.Near(0, NinjaRules.TraceColor(true, 6, 5, 2).Alpha, 0.001, "Après la fin : invisible");
        Check.Near(1, NinjaRules.TraceColor(true, 0, 5, 0).Green, 0.001, "Temps de virage nul : verte tout de suite");
        Check.Near(0, NinjaRules.TraceColor(true, 0, 5, 0).Red, 0.001, "Temps de virage nul : plus de rouge");
    }
}
