using System;
using HarmonyLib;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Reprise d'une victoire par le nouvel hôte. Le Vautour qui mange son dernier corps, le Bouffon
/// éliminé et le Pyromane qui allume le feu gagnent seuls : chaque joueur le constate, mais
/// l'hôte seul annonce la fin de partie, une fois. Si son jeu tombe à cet instant, la victoire
/// était perdue et la partie continuait (revue des déconnexions, 25 décembre 2026). Chaque
/// joueur retient donc la victoire constatée ; celui qui devient hôte l'annonce si la partie
/// n'a pas fini entre-temps. Les décisions suivent <see cref="PendingWinRules"/>.
/// </summary>
[HarmonyPatch]
public static class PendingWin
{
    private static Action? _announce;
    private static string _what = "";
    private static float _notedAt;
    private static bool _announcedHere;

    /// <summary>
    /// À appeler chez chaque joueur quand la victoire est constatée. L'hôte l'annonce aussitôt ;
    /// les autres la retiennent, au cas où ils deviendraient hôte avant la fin de la partie.
    /// </summary>
    /// <param name="what">La victoire en clair, pour le journal (« le Vautour Untel a mangé… »).</param>
    /// <param name="announce">L'annonce de la fin de partie, faite par l'hôte.</param>
    public static void Note(string what, Action announce)
    {
        _announce = announce;
        _what = what;
        _notedAt = Time.time;
        _announcedHere = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
        if (_announcedHere) announce();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart() => _announce = null;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
    public static void AfterGameEnd() => _announce = null;

    // Presque toujours rien à faire : une seule comparaison par image.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_announce == null) return;

        // Hors partie (salon, menu) : la victoire retenue est oubliée. Un joueur parti avant la fin
        // de la partie, puis hôte d'une autre dans la demi-minute, l'aurait annoncée à son lancement.
        if (ShipStatus.Instance == null)
        {
            _announce = null;
            return;
        }

        try
        {
            var age = Time.time - _notedAt;
            if (PendingWinRules.Expired(age))
            {
                _announce = null;
                return;
            }

            var client = AmongUsClient.Instance;
            var running = ShipStatus.Instance != null && client != null && !client.IsGameOver;
            if (!PendingWinRules.NewHostAnnounces(client != null && client.AmHost, _announcedHere, age, running)) return;

            _announcedHere = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Victoire en attente : {_what}. L'hôte d'alors ne l'a pas annoncée (parti à cet instant) ; ce jeu est devenu hôte et annonce la fin de partie, {age:0.0} s après.");
            _announce();
        }
        catch (Exception exception)
        {
            _announce = null;
            ProjetMogusPlugin.Logger.LogError($"Victoire en attente : annonce par le nouvel hôte impossible : {exception}");
        }
    }
}
