using System;
using HarmonyLib;
using InnerNet;

namespace ProjetMogus.Features.Online;

/// <summary>
/// Permet de lancer une partie en ligne à 3 joueurs (<see cref="MinPlayersRules"/>). Le jeu
/// garde ce minimum dans <c>GameStartManager.MinPlayers</c> et le lit dans son <c>Update</c>
/// pour activer le bouton « Commencer » : on le baisse juste avant. Seul le jeu de l'hôte
/// décide du lancement ; les autres joueurs n'ont pas besoin de ce changement.
/// </summary>
[HarmonyPatch]
public static class MinPlayersPatch
{
    private static bool _failed;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
    public static void BeforeLobbyUpdate(GameStartManager __instance)
    {
        if (_failed) return;

        try
        {
            var client = AmongUsClient.Instance;
            if (client == null) return;

            var wanted = MinPlayersRules.Minimum(__instance.MinPlayers, client.NetworkMode == NetworkModes.OnlineGame);
            if (wanted == __instance.MinPlayers) return;

            ProjetMogusPlugin.Logger.LogInfo(
                $"Salon en ligne : minimum de joueurs pour lancer baissé de {__instance.MinPlayers} à {wanted}.");
            __instance.MinPlayers = wanted;
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Salon en ligne : minimum de joueurs non baissé : {exception}");
        }
    }
}
