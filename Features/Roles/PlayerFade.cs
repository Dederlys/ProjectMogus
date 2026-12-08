using System.Collections.Generic;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Opacité d'un joueur vu d'ici, pour tous les rôles qui rendent invisible (Caméléon, Ninja).
/// Tout nouvel effet de ce genre doit passer par ici : la fonction du jeu pour le Fantôme
/// (<c>SetPhantomRoleAlpha</c>) oublie le nom de couleur affiché aux daltoniens, qui trahissait le
/// joueur invisible (trouvé par Z-Storm le 7 décembre 2026).
/// </summary>
public static class PlayerFade
{
    // Opacité normale des noms de couleur effacés en ce moment, par objet : elle leur est rendue ensuite.
    private static readonly Dictionary<int, float> ColorNameAlphas = new();

    /// <summary>Corps, chapeau, tenue, visière et familier à cette opacité, nom de couleur à la sienne (1 = normal).</summary>
    public static void Set(PlayerControl player, float alpha, float colorNameAlpha)
    {
        player.cosmetics.SetPhantomRoleAlpha(alpha);
        SetColorName(player, colorNameAlpha);
    }

    /// <summary>Le nom de couleur seul : sert aussi à le rendre à un joueur mort pendant qu'il était effacé.</summary>
    public static void SetColorName(PlayerControl player, float alpha)
    {
        var text = player.cosmetics.colorBlindText;
        if (text == null) return;

        var key = text.GetInstanceID();
        if (!ColorNameAlphas.TryGetValue(key, out var normal))
        {
            if (alpha >= 1f) return;

            normal = text.color.a;
            ColorNameAlphas[key] = normal;
            if (text.gameObject.activeInHierarchy)
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Invisibilité : le nom de couleur (daltoniens) de {(player.Data != null ? player.Data.PlayerName : "?")} s'efface avec lui (opacité normale {normal:0.##}).");
            }
        }

        var color = text.color;
        var wanted = normal * Mathf.Clamp01(alpha);
        if (Mathf.Abs(color.a - wanted) > 0.001f) text.color = new Color(color.r, color.g, color.b, wanted);
        if (alpha >= 1f) ColorNameAlphas.Remove(key);
    }
}
