using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace ProjetMogus.Features.Online;

/// <summary>
/// Ajoute le serveur moddé à la liste des régions, à l'arrivée au menu principal (les régions
/// sont alors chargées). Fait une seule fois : le jeu l'enregistre dans regionInfo.json, et la
/// région choisie ensuite par le joueur est gardée.
/// </summary>
[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class ModdedRegionPatch
{
    public static void Postfix()
    {
        var manager = ServerManager.Instance;
        if (manager == null || manager.AvailableRegions == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Régions : liste pas encore chargée, serveur moddé non ajouté.");
            return;
        }

        var addresses = new List<string?>();
        foreach (var known in manager.AvailableRegions)
        {
            if (known?.Servers == null) continue;
            foreach (var server in known.Servers) addresses.Add(server?.Ip);
        }

        if (!ModdedRegionRules.IsMissing(addresses))
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Régions : serveur moddé déjà dans la liste, région choisie « {manager.CurrentRegion?.Name} » gardée.");
            return;
        }

        var servers = new Il2CppReferenceArray<ServerInfo>(new[]
        {
            new ServerInfo("Http-1", ModdedRegionRules.Address, ModdedRegionRules.Port, false),
        });
        var region = new StaticHttpRegionInfo(
            ModdedRegionRules.Name, StringNames.NoTranslation, ModdedRegionRules.Address, servers, null);
        var before = manager.CurrentRegion?.Name;
        manager.AddOrUpdateRegion(region.Cast<IRegionInfo>());
        ProjetMogusPlugin.Logger.LogInfo(
            $"Régions : « {ModdedRegionRules.Name} » ajoutée ({ModdedRegionRules.Address}) ; région choisie « {before} » -> « {manager.CurrentRegion?.Name} ».");
    }
}
