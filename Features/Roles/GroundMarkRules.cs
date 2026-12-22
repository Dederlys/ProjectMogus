namespace ProjetMogus.Features.Roles;

/// <summary>
/// Profondeur des marques laissées au sol (sang du Sanglant, trace du Ninja). Dans le jeu, un
/// joueur est dessiné à la profondeur « hauteur sur la carte / 1000 » : plus bas sur la carte,
/// plus près de l'écran. Une marque au sol se pose juste derrière.
/// </summary>
/// <remarks>
/// Le 22 décembre 2026, sur Polus, le sang ne se voyait pas sur la rampe de la Navette : posé
/// 0,01 derrière les joueurs, il passait derrière la rampe, que la carte dessine elle aussi juste
/// derrière eux. La marge est ramenée à celle des empreintes du Détective. La profondeur de la
/// rampe n'a pas été lue dans le jeu : c'est une déduction de la capture, à revoir en jeu.
/// </remarks>
public static class GroundMarkRules
{
    /// <summary>De combien une marque au sol est derrière un joueur placé à la même hauteur.</summary>
    public const float BehindPlayers = 0.001f;

    /// <summary>Profondeur d'une marque plate posée à cette hauteur de la carte.</summary>
    public static float Depth(float y) => (y / 1000f) + BehindPlayers;

    /// <summary>
    /// Profondeur du fond d'une marque épaisse (un tas, dont les pièces s'étagent vers l'écran sur
    /// cette épaisseur) : sa pièce la plus proche de l'écran est à la profondeur d'une marque plate.
    /// </summary>
    public static float Depth(float y, float thickness) => Depth(y) + thickness;
}
