using System;
using System.Collections.Generic;
using ProjetMogus.Features.Roles.Medium;

namespace ProjetMogus.Tests;

/// <summary>Médium : quand il peut interroger, quelles réponses une âme peut donner, la blague.</summary>
public static class MediumRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Médium : interroge près d'une âme, en restant près d'elle, hors réunion", Asking));
        tests.Add(("Médium : réponses possibles selon qu'il y a un tueur et que la couleur est permise", Candidates));
        tests.Add(("Médium : blague sous la chance réglée, sinon une réponse possible", Pick));
        tests.Add(("Médium : information en plus seulement avec un tueur et une vraie réponse", Extra));
        tests.Add(("Médium : l'âme fait la moitié de la hauteur d'un personnage, pied à la même hauteur qu'avant", SoulSize));
        tests.Add(("Médium : l'âme qui s'en va monte de 1,5 en 1,5 s, en 2 zigzags de 0,20, et s'efface", Leaving));
    }

    private static void SoulSize()
    {
        var scale = MediumRules.SoulScale(MediumRules.CrewmateHeight, MediumRules.SoulDrawnHeight);
        Check.Near(MediumRules.CrewmateHeight / 2, MediumRules.SoulDrawnHeight * scale, 0.0001, "Hauteur dessinée : la moitié d'un personnage");
        Check.True(scale > 0.2f && scale < 0.25f, "Avec l'image actuelle (corps de 1,67) : un peu moins du quart de sa taille");
        Check.Near(0.5, MediumRules.SoulScale(crewmateHeight: 1f, soulDrawnHeight: 1f), 0.0001, "Image de la taille d'un personnage : échelle 0,5");
        Check.Near(1, MediumRules.SoulScale(1f, 0f), 0.0001, "Image sans hauteur : échelle laissée à 1");

        // Première image (drap de 0,90, sans auréole) : centre à 0,25 au-dessus, donc pied à -0,20.
        Check.Near(0.25, MediumRules.SoulCenterOffset(0.90f, 1f), 0.0001, "Première image, à l'échelle 1 : le centre d'origine");

        // Image à auréole : le centre de l'image est au-dessus du milieu du corps ; le pied du corps reste à -0,20.
        var offset = MediumRules.SoulCenterOffset(MediumRules.SoulDrawnHeight, scale, MediumRules.SoulBodyBelowCenter);
        var bodyCenter = offset - (MediumRules.SoulBodyBelowCenter * scale);
        Check.Near(-0.20, bodyCenter - (MediumRules.SoulDrawnHeight * scale / 2), 0.0001, "Réduite, avec auréole : le pied du corps n'a pas bougé");
        Check.True(offset > bodyCenter, "L'auréole remonte le centre de l'image");
    }

    private static void Leaving()
    {
        var start = MediumRules.Leave(0f);
        Check.Near(0, start.X, 0.0001, "Au départ : à sa place, de côté");
        Check.Near(0, start.Y, 0.0001, "Au départ : à sa place, en hauteur");
        Check.Near(MediumRules.SoulAlpha, start.Alpha, 0.0001, "Au départ : son opacité de repos");

        var end = MediumRules.Leave(MediumRules.LeaveSeconds);
        Check.Near(MediumRules.LeaveHeight, end.Y, 0.0001, "À la fin : montée de 1,5");
        Check.Near(0, end.X, 0.0001, "À la fin : revenue sur la verticale (nombre entier de zigzags)");
        Check.Near(0, end.Alpha, 0.0001, "À la fin : effacée");

        // 2 zigzags en 1,5 s : écart maximal à droite au huitième du temps, à gauche aux trois huitièmes.
        Check.Near(MediumRules.LeaveAmplitude, MediumRules.Leave(MediumRules.LeaveSeconds / 8f).X, 0.0001, "Premier écart : à droite, de l'amplitude réglée");
        Check.Near(-MediumRules.LeaveAmplitude, MediumRules.Leave(MediumRules.LeaveSeconds * 3f / 8f).X, 0.0001, "Puis à gauche");

        var half = MediumRules.Leave(MediumRules.LeaveSeconds / 2f);
        Check.Near(MediumRules.SoulAlpha / 2f, half.Alpha, 0.0001, "À mi-temps : à moitié effacée");
        Check.True(half.Y > 0f && half.Y < MediumRules.LeaveHeight / 2f, "À mi-temps : moins de la moitié de la montée, elle accélère");

        var previous = -1f;
        for (var step = 0; step <= 30; step++)
        {
            var drift = MediumRules.Leave(MediumRules.LeaveSeconds * step / 30f);
            Check.True(drift.Y > previous, "Elle ne redescend jamais");
            Check.True(drift.X <= MediumRules.LeaveAmplitude + 0.0001f && drift.X >= -MediumRules.LeaveAmplitude - 0.0001f, "Elle reste dans l'amplitude");
            previous = drift.Y;
        }

        Check.Near(0, MediumRules.Leave(-1f).Y, 0.0001, "Temps négatif : à sa place");
        Check.Near(MediumRules.LeaveHeight, MediumRules.Leave(10f).Y, 0.0001, "Temps dépassé : en haut, pas plus");
        Check.True(!MediumRules.LeaveDone(1.49f), "À 1,49 s : pas fini");
        Check.True(MediumRules.LeaveDone(MediumRules.LeaveSeconds), "À 1,5 s : fini, l'âme est retirée");
    }

    private static void Asking()
    {
        Check.True(MediumRules.CanAsk(soulInRange: true, canMove: true), "Cas normal");
        Check.True(!MediumRules.CanAsk(soulInRange: false, canMove: true), "Pas d'âme à portée");
        Check.True(!MediumRules.CanAsk(soulInRange: true, canMove: false), "Ne peut pas bouger");
        Check.True(MediumRules.AskContinues(soulInRange: true, mediumAlive: true, inMeeting: false), "Il reste près de l'âme");
        Check.True(!MediumRules.AskContinues(soulInRange: false, true, false), "Il s'éloigne");
        Check.True(!MediumRules.AskContinues(true, mediumAlive: false, false), "Il meurt");
        Check.True(!MediumRules.AskContinues(true, true, inMeeting: true), "Une réunion commence");
        Check.True(MediumRules.SoulLeaves(oneQuestionPerSoul: true), "Une seule question : l'âme part");
        Check.True(!MediumRules.SoulLeaves(oneQuestionPerSoul: false), "Par défaut : l'âme reste");
    }

    private static void Candidates()
    {
        var all = MediumRules.Candidates(hasKiller: true, colorAllowed: true);
        Check.Equal(4, all.Count, "Tueur connu, couleur permise : quatre réponses");
        Check.True(Contains(all, MediumHint.KillerColor) && Contains(all, MediumHint.KillerRole), "Dont le rôle et la couleur du tueur");

        var noColor = MediumRules.Candidates(hasKiller: true, colorAllowed: false);
        Check.Equal(3, noColor.Count, "Couleur interdite par le réglage : trois réponses");
        Check.True(!Contains(noColor, MediumHint.KillerColor), "Sans la couleur du tueur");

        var noKiller = MediumRules.Candidates(hasKiller: false, colorAllowed: true);
        Check.Equal(2, noKiller.Count, "Mort sans tueur : deux réponses");
        Check.True(Contains(noKiller, MediumHint.VictimRole) && Contains(noKiller, MediumHint.TimeSinceDeath), "Son rôle et l'ancienneté de sa mort");
        Check.True(!Contains(all, MediumHint.Joke), "La blague n'est jamais dans la liste : elle a son propre tirage");
    }

    private static void Pick()
    {
        Check.Equal(MediumHint.Joke, MediumRules.Pick(jokeRoll: 9, jokeChance: 10, hasKiller: true, colorAllowed: true, hintRoll: 0), "Tirage 9 sous 10 % : blague");
        Check.Equal(MediumHint.VictimRole, MediumRules.Pick(jokeRoll: 10, jokeChance: 10, true, true, hintRoll: 0), "Tirage 10 : pas de blague, première réponse");
        Check.Equal(MediumHint.TimeSinceDeath, MediumRules.Pick(50, 10, true, true, hintRoll: 1), "Deuxième réponse");
        Check.Equal(MediumHint.KillerRole, MediumRules.Pick(50, 10, true, true, hintRoll: 2), "Troisième réponse");
        Check.Equal(MediumHint.KillerColor, MediumRules.Pick(50, 10, true, true, hintRoll: 3), "Quatrième réponse");
        Check.Equal(MediumHint.VictimRole, MediumRules.Pick(50, 10, true, true, hintRoll: 4), "Le tirage boucle sur le nombre de réponses");
        Check.Equal(MediumHint.VictimRole, MediumRules.Pick(50, 10, true, colorAllowed: false, hintRoll: 3), "Couleur interdite : jamais tirée");
        Check.Equal(MediumHint.TimeSinceDeath, MediumRules.Pick(50, 10, hasKiller: false, true, hintRoll: 3), "Sans tueur : seulement ses deux réponses");
        Check.Equal(MediumHint.VictimRole, MediumRules.Pick(jokeRoll: 0, jokeChance: 0, true, true, hintRoll: 0), "Chance de blague à 0 : jamais de blague");
    }

    private static void Extra()
    {
        Check.True(MediumRules.GivesExtra(MediumHint.VictimRole, hasKiller: true, roll: 5, chance: 10), "Tirage sous la chance");
        Check.True(!MediumRules.GivesExtra(MediumHint.VictimRole, true, roll: 10, chance: 10), "Tirage au-dessus");
        Check.True(!MediumRules.GivesExtra(MediumHint.VictimRole, hasKiller: false, 5, 10), "Pas de tueur : rien à ajouter");
        Check.True(!MediumRules.GivesExtra(MediumHint.Joke, true, 5, 10), "Une blague n'apprend rien, même avec l'information en plus");
        Check.True(!MediumRules.GivesExtra(MediumHint.VictimRole, true, 0, chance: 0), "Réglage à 0 : jamais");
    }

    private static bool Contains(IReadOnlyList<MediumHint> hints, MediumHint wanted)
    {
        foreach (var hint in hints)
        {
            if (hint == wanted) return true;
        }

        return false;
    }
}
