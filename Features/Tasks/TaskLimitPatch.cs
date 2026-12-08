using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps;

namespace ProjetMogus.Features.Tasks;

/// <summary>
/// L'hôte distribue les tâches dans ShipStatus.Begin, puis les envoie à chaque joueur.
/// On remplace les trois compteurs vanilla uniquement pendant cet appel et on les restaure
/// aussitôt : les options vanilla synchronisées (et vues par le serveur) restent dans
/// leurs bornes, quel que soit le serveur utilisé.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Begin))]
public static class TaskLimitPatch
{
    private static readonly Int32OptionNames[] VanillaOptions =
    {
        Int32OptionNames.NumCommonTasks,
        Int32OptionNames.NumLongTasks,
        Int32OptionNames.NumShortTasks,
    };

    public static void Prefix(out int[]? __state)
    {
        __state = null;

        if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

        var options = GameOptionsManager.Instance?.CurrentGameOptions;
        if (options == null) return;

        var overrides = ResolveTaskCounts(options.MapId);
        if (overrides == null) return;

        var saved = new int[VanillaOptions.Length];
        for (var i = 0; i < VanillaOptions.Length; i++)
        {
            saved[i] = options.GetInt(VanillaOptions[i]);
            options.SetInt(VanillaOptions[i], overrides[i]);
        }

        __state = saved;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Tâches distribuées : {overrides[0]} communes, {overrides[1]} longues, {overrides[2]} courtes.");
    }

    public static void Postfix(int[]? __state)
    {
        if (__state == null) return;

        var options = GameOptionsManager.Instance?.CurrentGameOptions;
        if (options == null) return;

        for (var i = 0; i < VanillaOptions.Length; i++)
        {
            options.SetInt(VanillaOptions[i], __state[i]);
        }
    }

    /// <summary>
    /// Compteurs (communes, longues, courtes) à utiliser : ceux de la carte si elle a ses
    /// tâches propres, sinon ceux du groupe global, sinon null (réglages du lobby).
    /// </summary>
    internal static int[]? ResolveTaskCounts(int mapId)
    {
        var mapSettings = MapSettingsRegistry.Find(mapId);
        if (mapSettings is { OwnTasks: true })
        {
            return new[]
            {
                MapSettingsApplier.ToInt(mapSettings.CommonTasks),
                MapSettingsApplier.ToInt(mapSettings.LongTasks),
                MapSettingsApplier.ToInt(mapSettings.ShortTasks),
            };
        }

        var taskOptions = OptionGroupSingleton<TaskOptions>.Instance;
        if (taskOptions.Enabled)
        {
            return new[]
            {
                MapSettingsApplier.ToInt(taskOptions.CommonTasks),
                MapSettingsApplier.ToInt(taskOptions.LongTasks),
                MapSettingsApplier.ToInt(taskOptions.ShortTasks),
            };
        }

        return null;
    }
}
