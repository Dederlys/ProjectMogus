using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using ProjetMogus.Localization;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Distribution;

/// <summary>
/// Signale que les réglages « Répartition des rôles » ne pourront pas être tenus (demande de
/// l'utilisateur du 4 décembre 2026, « surtout à cause d'une variation du nombre de joueurs ») :
/// une ligne orange en haut de l'écran du salon, chez chaque joueur, recalculée deux fois par
/// seconde ; et, chez l'hôte, le même message quelques secondes après le début d'une partie
/// dont le tirage s'est écarté des réglages. La décision vient de
/// <see cref="RoleDistributionRules.Check"/>, la même règle que le tirage.
/// </summary>
/// <remarks>
/// Les réglages du mod et de l'onglet Rôles sont synchronisés par MiraAPI et le jeu : chaque
/// joueur calcule la même chose de son côté. Rien n'est envoyé par le réseau.
/// </remarks>
[HarmonyPatch]
public static class RoleDistributionWarning
{
    private const float LobbyRefreshSeconds = 0.5f;
    private const float StartSeconds = 10f;
    private static readonly Color Orange = new Color32(255, 140, 0, 255);

    // En haut du salon, loin du bouton « Commencer » et du compte des joueurs (en bas).
    private static readonly HudLine LobbyLine = new("ProjetMogusRoleDistributionWarning", Orange, 2.35f, 0.7f);
    // En partie, au-dessus de la ligne du bouton de développement « Rôle ».
    private static readonly HudLine StartLine = new("ProjetMogusRoleDistributionStart", Orange, -0.9f, 0.7f);

    private static float _nextLobbyCheck;
    private static string? _lobbyText;
    private static string? _pendingStart;
    private static float _startUntil;
    private static bool _failed;

    /// <summary>Appelé par le tirage chez l'hôte : le message s'affichera après l'introduction.</summary>
    public static void ShowAtStart(List<DistributionGap> gaps, int players)
    {
        _pendingStart = Texts.Get(TextKeys.RoleDistributionWarningStart) + "\n" + Lines(gaps, players);
        _startUntil = 0f;
    }

    // Nouveau salon : une erreur du précédent ne coupe ni l'avertissement ni le plafond.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    public static void AfterLobbyStart()
    {
        _failed = false;
        ImpostorRoleCap.Rearm();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;
        try
        {
            UpdateLobby();
            UpdateStart();
        }
        catch (Exception exception)
        {
            // Une erreur à chaque image remplirait le journal : on arrête l'affichage.
            _failed = true;
            LobbyLine.Hide();
            StartLine.Hide();
            ProjetMogusPlugin.Logger.LogError($"Répartition des rôles : avertissement arrêté jusqu'au prochain salon après une erreur : {exception}");
        }
    }

    private static void UpdateLobby()
    {
        if (LobbyBehaviour.Instance == null)
        {
            LobbyLine.Hide();
            _lobbyText = null;
            ImpostorRoleCap.Forget();
            return;
        }

        if (Time.time < _nextLobbyCheck) return;
        _nextLobbyCheck = Time.time + LobbyRefreshSeconds;

        // Le plafond d'abord : les écarts sont calculés sur le réglage déjà ramené.
        var reduced = ReducedWarning();
        var text = LobbyWarning(out var journal);
        if (text != _lobbyText)
        {
            _lobbyText = text;
            ProjetMogusPlugin.Logger.LogInfo(text == null
                ? "Répartition des rôles : plus d'avertissement dans le salon, les réglages peuvent être tenus."
                : $"Répartition des rôles : avertissement dans le salon : {journal}.");
        }

        var shown = reduced == null ? text : text == null ? reduced : reduced + "\n" + text;
        if (shown == null) LobbyLine.Hide();
        else LobbyLine.Show(shown);
    }

    private static void UpdateStart()
    {
        if (_pendingStart != null)
        {
            // Après l'introduction, une fois la partie lancée.
            if (LobbyBehaviour.Instance != null || ShipStatus.Instance == null || IntroScreen.IsShowing) return;

            StartLine.Show(_pendingStart);
            _pendingStart = null;
            _startUntil = Time.time + StartSeconds;
            return;
        }

        if (_startUntil > 0f && (Time.time >= _startUntil || MeetingHud.Instance != null || LobbyBehaviour.Instance != null))
        {
            _startUntil = 0f;
            StartLine.Hide();
        }
    }

    /// <summary>Plafonne les rôles d'imposteur (hôte) ; texte de l'avertissement s'il a fallu réduire, sinon nul.</summary>
    private static string? ReducedWarning()
    {
        if (GameOptionsManager.Instance == null || !RoleDistributionPatches.IsClassicMode()) return null;
        return ImpostorRoleCap.Check(GameOptionsManager.Instance.CurrentGameOptions);
    }

    /// <summary>Texte de l'avertissement du salon, ou nul si tout peut être tenu (ou hors mode classique).</summary>
    private static string? LobbyWarning(out string journal)
    {
        journal = "";
        if (GameData.Instance == null || RoleManager.Instance == null || GameOptionsManager.Instance == null) return null;
        if (!RoleDistributionPatches.IsClassicMode()) return null;
        // Réglage « Surprise » : pas de tirage par camp, donc rien à signaler.
        if (Surprise.SurpriseMode.IsOn()) return null;

        var players = 0;
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info != null && info.Object != null && !info.Disconnected) players++;
        }

        if (players == 0) return null;

        var options = GameOptionsManager.Instance.CurrentGameOptions;
        var impostors = Online.MinPlayersRules.Impostors(
            options.GetAdjustedNumImpostors(players), options.GetInt(AmongUs.GameOptions.Int32OptionNames.NumImpostors), players);
        var gaps = RoleDistributionRules.Check(players, impostors, RoleDistributionPatches.CurrentSettings(), RoleDistributionPatches.CollectRoles());
        if (gaps.Count == 0) return null;

        journal = $"{players} joueur(s), {impostors} imposteur(s) : " +
            string.Join(" ; ", gaps.ConvertAll(gap => RoleDistributionRules.Describe(gap, players)));
        return Texts.Get(TextKeys.RoleDistributionWarningTitle) + "\n" + Lines(gaps, players);
    }

    private static string Lines(List<DistributionGap> gaps, int players)
    {
        var text = new StringBuilder();
        foreach (var gap in gaps)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(Texts.Format(KeyOf(gap.Kind),
                ("%requested%", gap.Requested.ToString()),
                ("%possible%", gap.Possible.ToString()),
                ("%players%", players.ToString())));
        }

        return text.ToString();
    }

    private static string KeyOf(GapKind kind) => kind switch
    {
        GapKind.NeutralPlayers => TextKeys.RoleDistributionGapNeutralPlayers,
        GapKind.NeutralRoles => TextKeys.RoleDistributionGapNeutralRoles,
        GapKind.CrewmatePlayers => TextKeys.RoleDistributionGapCrewmatePlayers,
        GapKind.CrewmateRoles => TextKeys.RoleDistributionGapCrewmateRoles,
        GapKind.ImpostorPlayers => TextKeys.RoleDistributionGapImpostorPlayers,
        _ => TextKeys.RoleDistributionGapImpostorRoles,
    };
}
