using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Couleur des pseudos après un changement de rôle en cours de partie. Le jeu ne la calcule qu'à
/// la distribution des rôles (<c>PlayerControl.CoSetRole</c>) et à la création des cases d'une
/// réunion ; <c>RoleManager.SetRole</c> ne recolore que le pseudo du joueur local. Un Voleur
/// devenu imposteur voyait donc les autres imposteurs en blanc, et eux aussi (bêta-test B4.2).
/// </summary>
public static class NameColors
{
    /// <summary>
    /// Redemande au jeu la couleur de chaque pseudo, vu du joueur local. À appeler chez tous,
    /// juste après le changement de rôle. Les règles restent celles du jeu et de MiraAPI
    /// (<c>PlayerNameColor.Get</c>) : un imposteur voit les imposteurs, les autres restent blancs.
    /// </summary>
    public static void Refresh(string why)
    {
        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null || local.Data.Role == null) return;

            var changed = new List<string>();
            var seen = 0;
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || player.Data == null || player.Data.Role == null) continue;
                if (player.cosmetics == null || player.cosmetics.nameText == null) continue;

                seen++;
                var before = player.cosmetics.nameText.color;
                PlayerNameColor.Set(player);
                var after = player.cosmetics.nameText.color;
                if (Hex(before) != Hex(after)) changed.Add($"{player.Data.PlayerName} #{Hex(before)} -> #{Hex(after)}");
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Pseudos : couleurs recalculées ({why}) ; vu par {local.Data.PlayerName} ({(local.Data.Role.IsImpostor ? "imposteur" : "pas imposteur")}) ; " +
                $"{seen} pseudo(s) regardé(s), changés : {(changed.Count > 0 ? string.Join(", ", changed) : "aucun")}.");
        }
        catch (Exception exception)
        {
            // Seul l'affichage est en jeu : le changement de rôle lui-même doit continuer.
            ProjetMogusPlugin.Logger.LogError($"Pseudos : couleurs non recalculées ({why}) : {exception}");
        }
    }

    private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
}
