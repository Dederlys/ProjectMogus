using System;
using System.Collections;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using ProjetMogus.Features.Roles.Bomber;
using ProjetMogus.Features.Roles.Vulture;
using ProjetMogus.Ui;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Bait;

/// <summary>
/// Applique l'Appât : après chaque meurtre, que MiraAPI annonce chez tous les joueurs
/// (<see cref="AfterMurderEvent"/>, bouton Tuer du jeu comme meurtres des rôles du mod), le jeu
/// du tueur attend le délai puis signale le corps à sa place. Les autres joueurs ne font rien :
/// le signalement leur arrive comme n'importe quelle réunion. Si le Vautour mange le corps
/// pendant le délai, le tueur ne signale rien.
/// </summary>
[RegisterEventContainer]
public static class BaitEvents
{
    // Tirage du délai par le générateur de .NET : avec celui du jeu, trois meurtres de suite
    // ont donné 8 s entre 5 et 10 s (essai du 4 décembre 2026), ce qui ressemble trop peu à du hasard.
    private static readonly System.Random Dice = new();

    [RegisterEvent]
    public static void OnAfterMurder(AfterMurderEvent e)
    {
        try
        {
            var killer = e.Source;
            var bait = e.Target;
            if (killer == null || bait == null) return;
            var isBait = bait.HasModifier<BaitModifier>();
            var byBomb = BomberState.KilledByBomb(bait.PlayerId);
            if (!BaitRule.Triggers(isBait, killer.PlayerId == bait.PlayerId, byBomb))
            {
                if (isBait && byBomb)
                {
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Appât : {NameOf(bait)} (Appât) est tué par la bombe de {NameOf(killer)} ; une mort par la bombe ne déclenche pas l'Appât, personne ne signale le corps.");
                }

                return;
            }

            var names = $"{NameOf(bait)} (Appât) est tué par {NameOf(killer)}";
            if (!killer.AmOwner)
            {
                ProjetMogusPlugin.Logger.LogInfo($"Appât : {names} ; c'est le jeu du tueur qui signalera le corps.");
                return;
            }

            var options = OptionGroupSingleton<BaitOptions>.Instance;
            var min = (int)options.DelayMin;
            var max = (int)options.DelayMax;
            var delay = BaitRule.Delay(min, max, (low, high) => Dice.Next(low, high + 1));
            ProjetMogusPlugin.Logger.LogInfo(
                $"Appât : {names}, le joueur local ; signalement dans {delay} s (réglages : entre {min} et {max} s), " +
                (options.WarnKiller ? "éclair orange pour le prévenir." : "sans éclair (réglage coupé)."));

            if (options.WarnKiller) ScreenFlash.Show(BaitModifier.FlashColor);
            // La fiche du joueur, pas son personnage : si l'Appât, déjà mort, quitte la partie
            // pendant le délai, son personnage est détruit mais son corps reste à signaler.
            Coroutines.Start(CoReport(killer, bait.Data, delay));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Appât : meurtre non traité : {exception}");
        }
    }

    private static IEnumerator CoReport(PlayerControl killer, NetworkedPlayerInfo bait, int delay)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);

        try
        {
            var gameOver = ShipStatus.Instance == null || killer == null || bait == null
                || (AmongUsClient.Instance != null && AmongUsClient.Instance.IsGameOver);
            var killerIsAlive = killer != null && killer.Data != null && !killer.Data.IsDead;
            // Le repas du Vautour est annoncé à tous les joueurs : le jeu du tueur le connaît.
            var bodyEaten = bait != null && VultureState.HasEaten(bait.PlayerId);
            var decision = BaitRule.Decide(killerIsAlive, MeetingHud.Instance != null, gameOver, bodyEaten);
            ProjetMogusPlugin.Logger.LogInfo($"Appât : fin du délai de {delay} s, {BaitRule.Explain(decision)}.");

            if (decision == BaitReportDecision.Report) killer!.CmdReportDeadBody(bait!);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Appât : signalement impossible : {exception}");
        }
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";
}
