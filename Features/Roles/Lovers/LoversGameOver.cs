using System;
using System.Collections.Generic;
using MiraAPI.GameEnd;
using ProjetMogus.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Lovers;

/// <summary>
/// Fin de partie « les Amoureux gagnent ». L'hôte l'annonce quand le couple est vivant et
/// qu'il reste trois joueurs au plus (<see cref="LoversState"/>) ; MiraAPI transmet l'annonce
/// à tous les joueurs, qui la vérifient ici, puis arrête la partie.
/// </summary>
public sealed class LoversGameOver : CustomGameOver
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    /// <summary>Gagnants annoncés par l'hôte, retenus chez chaque joueur pour l'écran de fin.</summary>
    public static List<byte> WinnerIds { get; } = new();

    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        var allLovers = winners.Length > 0;
        foreach (var winner in winners)
        {
            if (winner == null || !LoversState.IsLover(winner.PlayerId)) allLovers = false;
        }

        var valid = LoversRules.IsValidWin(winners.Length, allLovers);
        WinnerIds.Clear();
        if (valid)
        {
            foreach (var winner in winners) WinnerIds.Add(winner.PlayerId);
        }

        ProjetMogusPlugin.Logger.LogInfo(valid
            ? $"Amoureux : victoire annoncée pour {winners[0].PlayerName} et {winners[1].PlayerName}, vivants à trois joueurs ou moins ; la partie s'arrête."
            : $"Amoureux : annonce de victoire refusée ({winners.Length} gagnants annoncés, ce ne sont pas les deux amoureux).");
        return valid;
    }

    /// <summary>Écran de fin : bandeau rose et ligne « Les Amoureux gagnent ».</summary>
    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        try
        {
            if (endGameManager.BackgroundBar != null) endGameManager.BackgroundBar.material.SetColor(ColorProperty, LoversState.Color);

            var winText = endGameManager.WinText;
            if (winText == null) return;

            var line = Object.Instantiate(winText.gameObject, winText.transform.parent);
            line.name = "ProjetMogusLoversWin";
            line.transform.position = winText.transform.position + new Vector3(0f, -0.5f, 0f);
            line.transform.localScale = winText.transform.localScale * 0.7f;

            var text = line.GetComponent<TMPro.TMP_Text>();
            text.text = Texts.Get(TextKeys.LoversWin);
            text.color = LoversState.Color;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Amoureux : écran de fin non personnalisé : {exception}");
        }
    }
}
