using HarmonyLib;

namespace ProjetMogus.Features.TestPlayers;

[HarmonyPatch]
public static class TestPlayerPatches
{
    // GameStartManager n'existe que dans le lobby : son Update sert d'horloge.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    public static void AfterLobbyUpdate(GameStartManager __instance) => TestPlayerSpawner.Reconcile(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Begin))]
    public static void AfterShipBegin() => TestPlayerSpawner.PlaceOnMap();

    /// <summary>
    /// Le jeu ne donne pas de tâches aux joueurs de test. Quand l'hôte est imposteur, il n'y a
    /// donc aucune tâche à faire et le jeu déclare aussitôt les équipiers vainqueurs « par les
    /// tâches » (0 faite sur 0). On compte alors une tâche fictive, jamais faite : la partie
    /// continue jusqu'à une vraie fin (éliminations, vote ou bouton « Fin »).
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameData), nameof(GameData.RecomputeTaskCounts))]
    public static void AfterTaskCount(GameData __instance)
    {
        if (__instance.TotalTasks != 0) return;
        if (!TestPlayerSpawner.IsLocalHost || !TestPlayerSpawner.HasTestPlayers()) return;

        __instance.TotalTasks = 1;
    }
}
