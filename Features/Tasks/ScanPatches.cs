using System;
using System.Globalization;
using HarmonyLib;
using MiraAPI.GameOptions;
using UnityEngine;

namespace ProjetMogus.Features.Tasks;

/// <summary>
/// Tâche « Scan » de l'infirmerie, deux options du groupe Tâches :
/// <list type="bullet">
/// <item>« plusieurs joueurs à la fois » : plus de file d'attente, le scan démarre tout de
/// suite même si un autre joueur est déjà sur le scanner ;</item>
/// <item>« position aléatoire » : le joueur se place à un endroit tiré au hasard sur le
/// scanner (voir <see cref="ScanSpot"/>) au lieu du même point pour tous, ce qui rend la
/// tâche plus facile à simuler.</item>
/// </list>
/// S'applique chez chaque joueur, pour son propre scan.
/// </summary>
/// <remarks>
/// La file d'attente du jeu : le scan d'un joueur n'avance que si le scanner est noté à son
/// nom (<c>MedScanSystem.CurrentUser</c>). On le note au nom du joueur local juste le temps
/// de la mise à jour de son écran de scan, puis on remet la valeur du jeu : la file tenue
/// par l'hôte n'est jamais modifiée.
/// </remarks>
[HarmonyPatch]
public static class ScanPatches
{
    private const int NoChange = -1;

    private static (float X, float Y) _offset;
    private static bool _hasOffset;
    private static bool _queueSkipLogged;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MedScanMinigame), nameof(MedScanMinigame.Begin))]
    public static void AfterBegin()
    {
        _queueSkipLogged = false;
        _hasOffset = OptionGroupSingleton<TaskOptions>.Instance.ScanRandomSpot;
        if (!_hasOffset) return;

        _offset = ScanSpot.Pick(System.Random.Shared, ScanSpot.RadiusX, ScanSpot.RadiusY);
        ProjetMogusPlugin.Logger.LogInfo(string.Format(
            CultureInfo.InvariantCulture,
            "Scan : position tirée au hasard, à ({0:0.00}, {1:0.00}) de l'emplacement habituel (écart maximal {2:0.00} x {3:0.00}).",
            _offset.X, _offset.Y, ScanSpot.RadiusX, ScanSpot.RadiusY));
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(MedScanMinigame), nameof(MedScanMinigame.FixedUpdate))]
    public static void BeforeFixedUpdate(MedScanMinigame __instance, out int __state)
    {
        __state = NoChange;
        if (!OptionGroupSingleton<TaskOptions>.Instance.ScanTogether) return;

        var system = __instance.medscan;
        var player = PlayerControl.LocalPlayer;
        if (system == null || player == null) return;

        var current = system.CurrentUser;
        if (current == player.PlayerId) return;

        if (!_queueSkipLogged)
        {
            _queueSkipLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Scan : file d'attente ignorée (scanner noté {DescribeUser(current)}), le scan démarre tout de suite.");
        }

        __state = current;
        system.CurrentUser = player.PlayerId;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MedScanMinigame), nameof(MedScanMinigame.FixedUpdate))]
    public static void AfterFixedUpdate(MedScanMinigame __instance, int __state)
    {
        if (__state == NoChange) return;

        var system = __instance.medscan;
        if (system != null) system.CurrentUser = (byte)__state;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.WalkPlayerTo))]
    public static void BeforeWalk(PlayerPhysics __instance, ref Vector2 worldPos)
    {
        if (!_hasOffset) return;

        var player = PlayerControl.LocalPlayer;
        if (player == null || __instance != player.MyPhysics) return;

        // Seulement la marche vers le scanner lui-même, pas celle vers la place d'attente.
        var scan = Minigame.Instance != null ? Minigame.Instance.TryCast<MedScanMinigame>() : null;
        if (scan == null || scan.state != MedScanMinigame.PositionState.WalkingToPad) return;

        worldPos += new Vector2(_offset.X, _offset.Y);
    }

    private static string DescribeUser(byte playerId)
    {
        if (playerId == byte.MaxValue) return "libre";

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? $"occupé par {info.PlayerName}" : $"occupé par le joueur {playerId}";
    }
}
