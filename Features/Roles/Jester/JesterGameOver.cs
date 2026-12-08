using System;
using System.Collections.Generic;
using MiraAPI.GameEnd;
using ProjetMogus.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Jester;

/// <summary>
/// Fin de partie « le Bouffon gagne ». L'hôte l'annonce quand le Bouffon est éliminé par vote
/// (<see cref="JesterPatches"/>) ; MiraAPI transmet l'annonce à tous les joueurs, qui la
/// vérifient ici, puis arrête la partie.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomGameOver.</remarks>
public sealed class JesterGameOver : CustomGameOver
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    /// <summary>
    /// Gagnants annoncés par l'hôte, retenus chez chaque joueur pour l'écran de fin : au moment
    /// où le jeu dresse sa liste de gagnants, le Bouffon éliminé n'a plus qu'un rôle de fantôme.
    /// </summary>
    public static List<byte> WinnerIds { get; } = new();

    /// <summary>Appelé chez chaque joueur quand l'annonce de l'hôte arrive.</summary>
    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        var winner = winners.Length > 0 ? winners[0] : null;
        var valid = JesterRules.IsValidWin(winners.Length, winner != null && JesterPatches.IsOrWasJester(winner.PlayerId));

        WinnerIds.Clear();
        if (valid) WinnerIds.Add(winner!.PlayerId);

        ProjetMogusPlugin.Logger.LogInfo(valid
            ? $"Bouffon : victoire annoncée pour {winner!.PlayerName}, éliminé par vote ; la partie s'arrête."
            : $"Bouffon : annonce de victoire refusée ({winners.Length} gagnants annoncés, le premier {(winner != null ? winner.PlayerName : "absent")} n'est pas le Bouffon).");
        return valid;
    }

    /// <summary>Écran de fin : bandeau à la couleur du Bouffon et ligne « Le Bouffon gagne ».</summary>
    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        try
        {
            if (endGameManager.BackgroundBar != null) endGameManager.BackgroundBar.material.SetColor(ColorProperty, JesterRole.Color);

            var winText = endGameManager.WinText;
            if (winText == null) return;

            var line = Object.Instantiate(winText.gameObject, winText.transform.parent);
            line.name = "ProjetMogusJesterWins";
            line.transform.position = winText.transform.position + new Vector3(0f, -0.5f, 0f);
            line.transform.localScale = winText.transform.localScale * 0.7f;

            var text = line.GetComponent<TMPro.TMP_Text>();
            text.text = Texts.Get(TextKeys.JesterWins);
            text.color = JesterRole.Color;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Bouffon : écran de fin non personnalisé : {exception}");
        }
    }
}
