using System;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Layout;
using ProjetMogus.Journal;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Outil de développement « Jumelles de The Fungle (essai seul) » : dans une partie locale avec
/// joueurs de test, chez l'hôte, un joueur de test se sert des jumelles pour que l'hôte essaie
/// seul ce qui demande d'habitude un second joueur.
/// « Un joueur de test les réclame » : quand l'hôte regarde, le joueur de test vient au poste de
/// guet et les réclame (décompte, éjection de l'hôte, délai de l'éjecté) ; il les garde
/// <see cref="DevBinocularRules.HoldFor"/> s puis les rend.
/// « Un joueur de test les reprend après vous » : peu après que l'hôte les a quittées, le joueur
/// de test les prend à l'endroit laissé par l'hôte et les garde un moment : l'hôte peut entrer
/// dans la zone vue (reflet) ou les réclamer à son tour (éjection du joueur de test).
/// Le joueur de test n'a pas d'écran : rien ne s'ouvre chez lui, seul l'arbitrage de l'hôte et
/// la zone vue (pour le reflet) le concernent. Décisions : <see cref="DevBinocularRules"/>.
/// </summary>
[HarmonyPatch]
public static class DevBinoculars
{
    private static byte _testPlayer = BinocularArbiter.Nobody;
    private static byte _lastOccupant = BinocularArbiter.Nobody;
    private static float _changedAt;
    private static bool _lastWasHost;
    private static bool _doneThisTurn;
    private static float _nextCheck;
    private static bool _failed;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _testPlayer = BinocularArbiter.Nobody;
        _lastOccupant = BinocularArbiter.Nobody;
        _changedAt = 0f;
        _lastWasHost = false;
        _doneThisTurn = false;
        _failed = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed || Time.time < _nextCheck) return;

        _nextCheck = Time.time + 0.25f;
        try
        {
            var mode = OptionGroupSingleton<TestPlayerOptions>.Instance.Binoculars;
            if (mode == DevBinocularMode.Off || !TestPlayerSpawner.IsLocalHost || !FungleBinoculars.OnFungle) return;
            if (!OptionGroupSingleton<Maps.Settings.FungleSettings>.Instance.BinocularsOneAtATime) return;
            if (MeetingHud.Instance != null) return;

            var host = PlayerControl.LocalPlayer;
            if (host == null) return;

            var arbiter = FungleBinoculars.Arbiter;
            var occupant = arbiter.Occupant;
            if (occupant != _lastOccupant)
            {
                if (_lastOccupant == host.PlayerId) _lastWasHost = true;
                else if (occupant != BinocularArbiter.Nobody) _lastWasHost = false;
                if (occupant == host.PlayerId) _doneThisTurn = false;
                _lastOccupant = occupant;
                _changedAt = Time.time;
            }

            var action = DevBinocularRules.Decide(
                mode,
                hostOccupant: occupant == host.PlayerId,
                testOccupant: occupant != BinocularArbiter.Nobody && occupant == _testPlayer,
                free: occupant == BinocularArbiter.Nobody,
                someoneWaiting: arbiter.Requester != BinocularArbiter.Nobody,
                lastOccupantWasHost: _lastWasHost,
                alreadyDoneThisTurn: _doneThisTurn,
                secondsSinceChange: Time.time - _changedAt);

            switch (action)
            {
                case DevBinocularAction.TestRequests:
                    Request(mode);
                    break;
                case DevBinocularAction.TestReleases:
                    DecisionJournal.Record($"Outil des jumelles : {FungleBinoculars.NameOf(_testPlayer)} les garde depuis {DevBinocularRules.HoldFor:0} s : il les rend.");
                    FungleBinoculars.HostReleaseOnBehalf(_testPlayer);
                    break;
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Outil des jumelles : arrêté pour cette partie : {exception}");
        }
    }

    private static void Request(DevBinocularMode mode)
    {
        _doneThisTurn = true;
        var test = FirstLivingTestPlayer();
        if (test == null)
        {
            DecisionJournal.Record("Outil des jumelles : aucun joueur de test vivant ; rien à faire.");
            return;
        }

        var console = FungleBinoculars.NearestConsole(test.GetTruePosition(), out _);
        if (console == null)
        {
            DecisionJournal.Record("Outil des jumelles : console des jumelles introuvable ; rien à faire.");
            return;
        }

        // Le joueur de test est amené devant la console pour être « près des jumelles ».
        Vector2 spot = console.transform.position;
        try
        {
            test.NetTransform.SnapTo(spot);
        }
        catch (Exception)
        {
            test.transform.position = new Vector3(spot.x, spot.y, test.transform.position.z);
        }

        _testPlayer = test.PlayerId;
        var distance = Vector2.Distance(test.GetTruePosition(), console.transform.position);
        DecisionJournal.Record(
            $"Outil des jumelles ({mode}) : {FungleBinoculars.NameOf(test.PlayerId)} est amené au poste de guet (à {distance:0.00} de la console) et demande les jumelles.");
        FungleBinoculars.HostRequest(test.PlayerId);
    }

    private static PlayerControl? FirstLivingTestPlayer()
    {
        for (var number = 1; number <= 15; number++)
        {
            var player = TestPlayerSpawner.TestPlayerNumber(number);
            if (player == null) return null;
            if (player.Data != null && !player.Data.IsDead && !player.Data.Disconnected) return player;
        }

        return null;
    }
}
