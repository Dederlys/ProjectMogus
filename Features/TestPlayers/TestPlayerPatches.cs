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
    public static void AfterShipBegin() => TestPlayerSpawner.PlaceOnMap(meeting: false);

    // Le jeu replace les vrais joueurs à l'ouverture de la réunion, derrière l'écran de vote.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart() => TestPlayerSpawner.PlaceOnMap(meeting: true);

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
