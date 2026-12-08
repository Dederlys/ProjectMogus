using HarmonyLib;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Retient la carte jouée pour l'option « jamais deux fois la même carte de suite ».
/// ShipStatus.Begin s'exécute à chaque début de partie côté hôte (vérifié en jeu).
/// GameStartManager.FinallyBegin, utilisé auparavant, ne retenait rien : deux parties de suite
/// sur la même carte malgré l'option, sans doute parce que le jeu ne l'appelle pas.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Begin))]
public static class MapPlayedPatch
{
    public static void Prefix()
    {
        if (AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost) MapSession.OnGameStarted();
    }
}
