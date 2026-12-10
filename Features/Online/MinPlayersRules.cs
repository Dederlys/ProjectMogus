namespace ProjetMogus.Features.Online;

/// <summary>
/// Nombre de joueurs qu'il faut dans le salon pour lancer une partie. En ligne, le jeu en
/// demande 4 ; le mod descend à 3, pour jouer quand un joueur manque (demande de l'utilisateur
/// le 10 décembre 2026). En local, rien ne change : les joueurs de test complètent le salon.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class MinPlayersRules
{
    /// <summary>Minimum du mod pour une partie en ligne.</summary>
    public const int OnlineMinimum = 3;

    /// <summary>
    /// Minimum à appliquer : en ligne, 3 au plus (jamais plus haut que celui du jeu) ; hors
    /// ligne, celui du jeu.
    /// </summary>
    public static int Minimum(int gameMinimum, bool isOnline) =>
        isOnline && gameMinimum > OnlineMinimum ? OnlineMinimum : gameMinimum;
}
