using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Mayor;

/// <summary>
/// Règle du vote du Maire, d'après Better Other Roles (voir docs/regles-roles-bor.md) : son
/// vote pèse toujours double, vote blanc compris. On l'obtient en ajoutant un second vote
/// identique à la liste des votes de la réunion : le compte et l'affichage (deux icônes) en
/// découlent. Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
/// <remarks>
/// Le choix entre vote double et vote simple a été écrit puis retiré le 3 décembre 2026, à la
/// demande de l'utilisateur.
/// </remarks>
public static class MayorVoteRule
{
    /// <summary>Poids du vote du Maire.</summary>
    public const int DoubleWeight = 2;

    /// <summary>Poids du vote d'un joueur : 2 pour un Maire, 1 sinon.</summary>
    public static int WeightOf(bool isMayor) => isMayor ? DoubleWeight : 1;

    /// <summary>
    /// Votes à ajouter à ceux de la réunion pour que chaque vote ait son poids : un double par
    /// voix supplémentaire.
    /// </summary>
    /// <param name="votes">Votes émis (votant, cible ; la cible peut être le vote blanc).</param>
    /// <param name="weightOf">Poids du vote de ce votant.</param>
    public static List<(byte Voter, byte Suspect)> ExtraVotes(
        IReadOnlyList<(byte Voter, byte Suspect)> votes,
        Func<byte, int> weightOf)
    {
        var extra = new List<(byte Voter, byte Suspect)>();
        foreach (var vote in votes)
        {
            var weight = weightOf(vote.Voter);
            for (var copy = 1; copy < weight; copy++) extra.Add(vote);
        }

        return extra;
    }
}
