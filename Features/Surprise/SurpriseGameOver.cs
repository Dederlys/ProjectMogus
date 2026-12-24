using System;
using System.Collections.Generic;
using MiraAPI.GameEnd;
using ProjetMogus.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Surprise;

/// <summary>
/// Fin d'une partie « Surprise » : le dernier survivant gagne, ou personne s'il ne reste plus
/// aucun vivant. L'hôte l'annonce (<see cref="SurpriseMode"/>) ; MiraAPI transmet l'annonce à
/// tous les joueurs, qui la vérifient ici, puis arrête la partie.
/// </summary>
/// <remarks>MiraAPI enregistre seul les classes qui dérivent de CustomGameOver.</remarks>
public sealed class SurpriseGameOver : CustomGameOver
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    // Bandeau de l'écran de fin quand personne n'a survécu.
    private static readonly Color NobodyColor = new Color32(128, 128, 128, 255);

    /// <summary>
    /// Gagnant annoncé par l'hôte (aucun ou un seul), retenu chez chaque joueur pour l'écran de
    /// fin : le jeu, lui, ne connaît pas cette fin et ne donnerait la victoire à personne.
    /// </summary>
    public static List<byte> WinnerIds { get; } = new();

    /// <summary>Appelé chez chaque joueur quand l'annonce de l'hôte arrive.</summary>
    public override bool VerifyCondition(PlayerControl playerControl, NetworkedPlayerInfo[] winners)
    {
        var winner = winners.Length > 0 ? winners[0] : null;
        var modeOn = SurpriseMode.IsOn();
        var valid = modeOn && SurpriseRules.IsValidWin(winners.Length, winner != null && !winner.IsDead && !winner.Disconnected);

        WinnerIds.Clear();
        if (valid && winner != null) WinnerIds.Add(winner.PlayerId);

        ProjetMogusPlugin.Logger.LogInfo(valid
            ? "Surprise : fin de partie annoncée, " + (winner != null ? $"{winner.PlayerName} est le dernier survivant et gagne" : "plus aucun survivant, personne ne gagne") + " ; la partie s'arrête."
            : $"Surprise : annonce de fin refusée ({winners.Length} gagnant(s) annoncé(s), le premier {(winner != null ? winner.PlayerName + (winner.IsDead ? ", mort" : ", vivant") : "absent")} ; réglage « Surprise » {(modeOn ? "en marche" : "pas en marche")}).");
        return valid;
    }

    /// <summary>Écran de fin : bandeau rouge et « Dernier survivant », ou gris et « Aucun survivant ».</summary>
    public override void AfterEndGameSetup(EndGameManager endGameManager)
    {
        try
        {
            var someone = WinnerIds.Count > 0;
            var color = someone ? Palette.ImpostorRed : NobodyColor;
            if (endGameManager.BackgroundBar != null) endGameManager.BackgroundBar.material.SetColor(ColorProperty, color);

            var winText = endGameManager.WinText;
            if (winText == null) return;

            var line = Object.Instantiate(winText.gameObject, winText.transform.parent);
            line.name = "ProjetMogusSurpriseEnd";
            line.transform.position = winText.transform.position + new Vector3(0f, -0.5f, 0f);
            line.transform.localScale = winText.transform.localScale * 0.7f;

            var text = line.GetComponent<TMPro.TMP_Text>();
            text.text = Texts.Get(someone ? TextKeys.SurpriseLastSurvivor : TextKeys.SurpriseNobodyLeft);
            text.color = color;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Surprise : écran de fin non personnalisé : {exception}");
        }
    }
}
