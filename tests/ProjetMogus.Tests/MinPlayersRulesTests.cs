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
    }

    private static void Minimum()
    {
        Check.Equal(3, MinPlayersRules.Minimum(gameMinimum: 4, isOnline: true), "En ligne, 4 du jeu : 3");
        Check.Equal(3, MinPlayersRules.Minimum(gameMinimum: 3, isOnline: true), "Déjà 3 : inchangé");
        Check.Equal(2, MinPlayersRules.Minimum(gameMinimum: 2, isOnline: true), "Jamais plus haut que le jeu");
        Check.Equal(4, MinPlayersRules.Minimum(gameMinimum: 4, isOnline: false), "En local : celui du jeu");
    }
}
