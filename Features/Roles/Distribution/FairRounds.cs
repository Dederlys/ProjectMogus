using System;
using System.Collections.Generic;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>
/// Partage équitable entre plusieurs options réglées en plusieurs exemplaires (demande de
/// l'utilisateur, 8 décembre 2026 : Sanglant, Caméléon et Appât à 15 et 100 %, et que des Sanglants).
/// On sert par tours : un exemplaire de chaque option, puis un deuxième de chacune, etc.
/// Sert aux rôles à 100 % (<see cref="RoleDistributionRules"/>) et aux modificateurs
/// (<see cref="ModifierDrawRules"/>).
/// </summary>
/// <remarks>Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.</remarks>
public static class FairRounds
{
    /// <summary>Ordre dans lequel servir tous les exemplaires ; s'il manque des places, on s'arrête en route.</summary>
    /// <param name="copies">Nombre d'exemplaires de chaque option.</param>
    /// <param name="first">Vrai pour une option servie avant les autres dans chaque tour.</param>
    /// <param name="next">Hasard : entier de 0 à n exclu.</param>
    /// <returns>Rangs des options ; l'ordre est tiré au sort à chaque tour.</returns>
    public static List<int> Order(IReadOnlyList<int> copies, Func<int, bool> first, Func<int, int> next)
    {
        var order = new List<int>();
        for (var round = 1; ; round++)
        {
            var before = order.Count;
            AddShuffled(round, wanted: true);
            AddShuffled(round, wanted: false);
            if (order.Count == before) return order;
        }

        void AddShuffled(int round, bool wanted)
        {
            var options = new List<int>();
            for (var option = 0; option < copies.Count; option++)
            {
                if (copies[option] >= round && first(option) == wanted) options.Add(option);
            }

            while (options.Count > 0)
            {
                var index = next(options.Count);
                order.Add(options[index]);
                options.RemoveAt(index);
            }
        }
    }
}
