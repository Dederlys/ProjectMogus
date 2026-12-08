using HarmonyLib;

namespace ProjetMogus.Features.Maps;

[HarmonyPatch(typeof(GameStartManager))]
public static class MapRotationPatches
{
    private static bool IsHost => AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;

    // Le compte à rebours peut démarrer depuis BeginGame ou, après une confirmation,
    // directement depuis ReallyBegin : on écoute les deux.
    [HarmonyPostfix]
    [HarmonyPatch(nameof(GameStartManager.BeginGame))]
    public static void AfterBeginGame(GameStartManager __instance) => NotifyIfCountdown(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(GameStartManager.ReallyBegin))]
    public static void AfterReallyBegin(GameStartManager __instance) => NotifyIfCountdown(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(nameof(GameStartManager.Update))]
    public static void AfterUpdate(GameStartManager __instance)
    {
        // Appelé à chaque image : on sort au plus tôt quand il n'y a rien à faire.
        if (!MapSession.HasLobbyWork) return;
        if (!IsHost) return;
        if (__instance.startState != GameStartManager.StartingStates.NotStarting) return;

        MapSession.OnLobbyIdle();
    }

    private static void NotifyIfCountdown(GameStartManager manager)
    {
        if (!IsHost) return;
        if (manager.startState != GameStartManager.StartingStates.Countdown) return;

        MapSession.OnCountdownStarted();
    }
}
