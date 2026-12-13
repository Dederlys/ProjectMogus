namespace ProjetMogus.Features.Roles;

/// <summary>
/// Délai des boutons du mod au début d'une partie. MiraAPI ne donne son premier délai à un
/// bouton qu'à la création de l'interface (l'arrivée dans le salon), puis remet les délais à
/// chaque réunion : au début d'une partie, un bouton gardait ce qui restait de la partie
/// d'avant (vu par l'utilisateur le 13 décembre 2026 : « Boîte » à 22,5 s sur une carte, 2 s sur
/// la suivante). Dans Better Other Roles, chaque bouton part sur son délai entier, ou sur son
/// « premier délai » quand le rôle en a un (Pyromane, Ninja).
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class ButtonStartRules
{
    /// <summary>
    /// Vrai si cette reprise de manche est un début de partie : les boutons partent alors sur
    /// leur premier délai. Après une réunion, MiraAPI remet lui-même les délais.
    /// </summary>
    public static bool SetsFirstCooldowns(bool roundStartedByIntro) => roundStartedByIntro;

    /// <summary>Délai de départ d'un bouton : son premier délai, jamais négatif.</summary>
    public static float FirstTimer(float initialCooldown) => initialCooldown > 0f ? initialCooldown : 0f;
}
