using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Ordre alphabétique d'une liste de rôles, d'après les noms affichés (demande de l'utilisateur,
/// 7 décembre 2026). Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class RoleListRules
{
    /// <summary>
    /// Places actuelles des noms, dans l'ordre où les montrer : le choix épinglé d'abord, puis
    /// l'ordre alphabétique sans tenir compte des accents ni des majuscules.
    /// </summary>
    /// <param name="names">Noms affichés, dans la langue du joueur.</param>
    /// <param name="pinned">Place actuelle du choix qui reste toujours en premier (« Aléatoire »).</param>
    public static int[] Order(IReadOnlyList<string> names, int pinned) =>
        Enumerable.Range(0, names.Count)
            .OrderBy(index => index == pinned ? 0 : 1)
            .ThenBy(index => SortKey(names[index]), StringComparer.Ordinal)
            .ToArray();

    /// <summary>
    /// Nom en minuscules et sans accent. Fait à la main : les comparaisons propres à une langue
    /// dépendent de ce que le système fournit au jeu, et peuvent manquer (Android).
    /// </summary>
    public static string SortKey(string name)
    {
        var key = new StringBuilder(name.Length);
        foreach (var letter in name)
        {
            key.Append(letter switch
            {
                'à' or 'â' or 'ä' or 'á' or 'À' or 'Â' or 'Ä' or 'Á' => "a",
                'ç' or 'Ç' => "c",
                'é' or 'è' or 'ê' or 'ë' or 'É' or 'È' or 'Ê' or 'Ë' => "e",
                'î' or 'ï' or 'í' or 'Î' or 'Ï' or 'Í' => "i",
                'ô' or 'ö' or 'ó' or 'Ô' or 'Ö' or 'Ó' => "o",
                'ù' or 'û' or 'ü' or 'ú' or 'Ù' or 'Û' or 'Ü' or 'Ú' => "u",
                'œ' or 'Œ' => "oe",
                _ => char.ToLowerInvariant(letter).ToString(),
            });
        }

        return key.ToString();
    }
}
