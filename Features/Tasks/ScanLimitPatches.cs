using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Journal;

namespace ProjetMogus.Features.Tasks;

/// <summary>
/// Lève, chez l'hôte, la limite de trois scans par partie (voir <see cref="ScanLimitRule"/>),
/// et note combien de scans chaque joueur a reçus.
/// </summary>
/// <remarks>
/// <c>ShipStatus.Begin</c> met son compteur <c>numScans</c> à zéro, appelle
/// <c>AssignTaskIndexes</c>, puis distribue les tâches : on change le compteur juste après
/// <c>AssignTaskIndexes</c>, sans toucher à la distribution elle-même.
/// </remarks>
[HarmonyPatch(typeof(ShipStatus))]
public static class ScanLimitPatches
{
    // Vrai seulement pendant ShipStatus.Begin, si la limite doit être levée.
    private static bool _lift;
    private static string? _why;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(ShipStatus.Begin))]
    public static void BeforeBegin()
    {
        _lift = false;
        _why = null;
        try
        {
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

            var options = GameOptionsManager.Instance?.CurrentGameOptions;
            var logic = GameManager.Instance != null ? GameManager.Instance.LogicOptions : null;
            if (options == null || logic == null) return;

            var visualTasks = logic.GetVisualTasks();
            var modCounts = TaskLimitPatch.ResolveTaskCounts(options.MapId) != null;
            var together = OptionGroupSingleton<TaskOptions>.Instance.ScanTogether;
            _lift = ScanLimitRule.ShouldLift(visualTasks, modCounts, together);
            _why = ScanLimitRule.Explain(visualTasks, modCounts, together);
        }
        catch (Exception exception)
        {
            _lift = false;
            ProjetMogusPlugin.Logger.LogError($"Scan : limite du jeu gardée, réglages illisibles : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(ShipStatus.AssignTaskIndexes))]
    public static void AfterAssignTaskIndexes(ShipStatus __instance)
    {
        if (_lift) __instance.numScans = ScanLimitRule.LiftedCount;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(ShipStatus.Begin))]
    public static void AfterBegin(ShipStatus __instance)
    {
        var lift = _lift;
        var why = _why;
        _lift = false;
        _why = null;
        if (why == null) return;

        try
        {
            if (lift)
            {
                if (!ScanLimitRule.WasLifted(__instance.numScans))
                {
                    ProjetMogusPlugin.Logger.LogWarning(
                        $"Scan : la limite du jeu n'a pas pu être levée (compteur du jeu : {__instance.numScans}).");
                }

                __instance.numScans = 0;
            }

            DecisionJournal.Record($"Tâche Scan : {why}.\n  Scans reçus : {DescribeScans(__instance)}");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Scan : décompte par joueur impossible : {exception}");
        }
    }

    private static string DescribeScans(ShipStatus ship)
    {
        var parts = new List<string>();
        foreach (var info in GameData.Instance.AllPlayers)
        {
            if (info == null || info.Disconnected || info.Tasks == null) continue;

            var scans = 0;
            foreach (var task in info.Tasks)
            {
                var model = ship.GetTaskById(task.TypeId);
                if (model != null && model.TaskType == TaskTypes.SubmitScan) scans++;
            }

            parts.Add($"{info.PlayerName} {scans}");
        }

        return parts.Count == 0 ? "aucun joueur" : string.Join(", ", parts);
    }
}
