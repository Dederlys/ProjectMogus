using System;
using System.Collections.Generic;
using MiraAPI.GameEnd;
using ProjetMogus.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Fin de partie « le Pyromane gagne ». L'hôte l'annonce quand le Pyromane allume le feu
/// (<see cref="ArsonistState"/>) ; MiraAPI transmet l'annonce à tous les joueurs, qui la
/// vérifient ici, puis arrête la partie.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomGameOver.</remarks>
public sealed class ArsonistGameOver : CustomGameOver
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    /// <summary>Gagnant annoncé par l'hôte, retenu chez chaque joueur pour l'écran de fin.</summary>
    public static List<byte> WinnerIds { get; } = new();

    /// <summary>Appelé chez chaque joueur quand l'annonce de l'hôte arrive.</summary>
    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        var winner = winners.Length > 0 ? winners[0] : null;
        var valid = ArsonistRules.IsValidWin(winners.Length, ArsonistRole.Is(winner));

        WinnerIds.Clear();
        if (valid) WinnerIds.Add(winner!.PlayerId);

        ProjetMogusPlugin.Logger.LogInfo(valid
            ? $"Pyromane : victoire annoncée pour {winner!.PlayerName}, qui a allumé le feu ; la partie s'arrête."
            : $"Pyromane : annonce de victoire refusée ({winners.Length} gagnants annoncés, le premier {(winner != null ? winner.PlayerName : "absent")} n'est pas le Pyromane).");
        return valid;
    }

    /// <summary>Écran de fin : bandeau à la couleur du Pyromane et ligne « Le Pyromane gagne ».</summary>
    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        try
        {
            if (endGameManager.BackgroundBar != null) endGameManager.BackgroundBar.material.SetColor(ColorProperty, ArsonistRole.Color);

            var winText = endGameManager.WinText;
            if (winText == null) return;

            var line = Object.Instantiate(winText.gameObject, winText.transform.parent);
            line.name = "ProjetMogusArsonistWins";
            line.transform.position = winText.transform.position + new Vector3(0f, -0.5f, 0f);
            line.transform.localScale = winText.transform.localScale * 0.7f;

            var text = line.GetComponent<TMPro.TMP_Text>();
            text.text = Texts.Get(TextKeys.ArsonistWins);
            text.color = ArsonistRole.Color;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Pyromane : écran de fin non personnalisé : {exception}");
        }
    }
}
