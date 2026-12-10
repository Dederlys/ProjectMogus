using System;
using System.Collections.Generic;
using ProjetMogus.Features.Online;

namespace ProjetMogus.Tests;

/// <summary>Minimum de joueurs pour lancer une partie : 3 en ligne, celui du jeu en local.</summary>
public static class MinPlayersRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Salon : en ligne, partie lancée à 3 ; en local, minimum du jeu gardé", Minimum));
        tests.Add(("Salon : à 3 joueurs, 1 imposteur gardé même si le jeu n'en prévoit aucun", Impostors));
    }

    private static void Impostors()
    {
        Check.Equal(1, MinPlayersRules.Impostors(gameAdjusted: 0, setting: 1, players: 3), "3 joueurs : le jeu dit 0, on garde 1");
        Check.Equal(1, MinPlayersRules.Impostors(gameAdjusted: 0, setting: 3, players: 3), "Réglage à 3 : un seul à 3 joueurs");
        Check.Equal(0, MinPlayersRules.Impostors(gameAdjusted: 0, setting: 0, players: 3), "Réglage à 0 : aucun");
        Check.Equal(0, MinPlayersRules.Impostors(gameAdjusted: 0, setting: 1, players: 2), "2 joueurs : aucun");
        Check.Equal(1, MinPlayersRules.Impostors(gameAdjusted: 1, setting: 2, players: 5), "5 joueurs : celui du jeu");
        Check.Equal(2, MinPlayersRules.Impostors(gameAdjusted: 2, setting: 2, players: 9), "9 joueurs : celui du jeu");
    }

    private static void Minimum()
    {
        Check.Equal(3, MinPlayersRules.Minimum(gameMinimum: 4, isOnline: true), "En ligne, 4 du jeu : 3");
        Check.Equal(3, MinPlayersRules.Minimum(gameMinimum: 3, isOnline: true), "Déjà 3 : inchangé");
        Check.Equal(2, MinPlayersRules.Minimum(gameMinimum: 2, isOnline: true), "Jamais plus haut que le jeu");
        Check.Equal(4, MinPlayersRules.Minimum(gameMinimum: 4, isOnline: false), "En local : celui du jeu");
    }
}
