using System.Collections.Generic;
using System.Linq;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Calculs sur les réseaux d'évents : quels évents communiquent (pour leur couleur sur la
/// carte) et comment ajouter des liens à un réseau existant. Logique pure, sans dépendance au
/// jeu : testée par tests/ProjetMogus.Tests. Les évents sont désignés par leur rang dans la
/// liste fournie.
/// </summary>
public static class VentGroups
{
    /// <summary>Numéro de groupe d'un évent relié à aucun autre.</summary>
    public const int Alone = -1;

    /// <summary>Sortie d'évent inutilisée.</summary>
    public const int Free = -1;

    /// <summary>Nombre de sorties d'un évent dans le jeu : gauche, droite, centre.</summary>
    public const int ExitCount = 3;

    /// <summary>Ce qu'il est advenu d'un lien demandé à <see cref="AddLinks"/>.</summary>
    public enum LinkResult
    {
        /// <summary>Lien posé dans les deux sens.</summary>
        Added,

        /// <summary>Les deux évents communiquaient déjà dans les deux sens.</summary>
        AlreadyLinked,

        /// <summary>Un des deux évents n'a plus de sortie libre : rien n'a été changé.</summary>
        NoFreeExit,

        /// <summary>Évent inconnu, ou lien d'un évent vers lui-même : rien n'a été changé.</summary>
        Invalid,
    }

    /// <summary>
    /// Groupe de chaque évent : deux évents ont le même numéro s'ils communiquent, directement
    /// ou par étapes. Les groupes sont numérotés à partir de 0 dans l'ordre de leur premier
    /// évent ; un évent sans lien reçoit <see cref="Alone"/>.
    /// </summary>
    public static int[] Components(int count, IReadOnlyList<(int From, int To)> links)
    {
        var parent = Enumerable.Range(0, count).ToArray();
        int Root(int i)
        {
            while (parent[i] != i) i = parent[i] = parent[parent[i]];
            return i;
        }

        var linked = new bool[count];
        foreach (var (from, to) in links)
        {
            if (from < 0 || to < 0 || from >= count || to >= count || from == to) continue;
            linked[from] = linked[to] = true;
            parent[Root(from)] = Root(to);
        }

        var numbers = new Dictionary<int, int>();
        var groups = new int[count];
        for (var i = 0; i < count; i++)
        {
            if (!linked[i])
            {
                groups[i] = Alone;
                continue;
            }

            var root = Root(i);
            if (!numbers.TryGetValue(root, out var number)) numbers[root] = number = numbers.Count;
            groups[i] = number;
        }

        return groups;
    }

    /// <summary>
    /// Ajoute des liens à double sens à un réseau, sans toucher aux liens existants : chaque
    /// lien prend la première sortie libre de chacun des deux évents. Un lien qui ne tient pas
    /// (plus de sortie libre d'un côté) est refusé en entier, jamais posé dans un seul sens.
    /// </summary>
    /// <param name="exits">
    /// Sorties de chaque évent (<see cref="ExitCount"/> cases : rang de l'évent visé, ou
    /// <see cref="Free"/>). Modifié sur place.
    /// </param>
    /// <returns>Le résultat de chaque lien, dans l'ordre demandé.</returns>
    public static LinkResult[] AddLinks(int[][] exits, IReadOnlyList<(int A, int B)> links)
    {
        var results = new LinkResult[links.Count];
        for (var i = 0; i < links.Count; i++)
        {
            var (a, b) = links[i];
            if (a < 0 || b < 0 || a >= exits.Length || b >= exits.Length || a == b)
            {
                results[i] = LinkResult.Invalid;
                continue;
            }

            var aToB = exits[a].Contains(b);
            var bToA = exits[b].Contains(a);
            if (aToB && bToA)
            {
                results[i] = LinkResult.AlreadyLinked;
                continue;
            }

            var slotA = aToB ? 0 : System.Array.IndexOf(exits[a], Free);
            var slotB = bToA ? 0 : System.Array.IndexOf(exits[b], Free);
            if (slotA < 0 || slotB < 0)
            {
                results[i] = LinkResult.NoFreeExit;
                continue;
            }

            if (!aToB) exits[a][slotA] = b;
            if (!bToA) exits[b][slotB] = a;
            results[i] = LinkResult.Added;
        }

        return results;
    }
}
