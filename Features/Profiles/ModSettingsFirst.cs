using System;
using System.Collections;
using HarmonyLib;
using MiraAPI.Patches.Options;
using Reactor.Utilities;

namespace ProjetMogus.Features.Profiles;

/// <summary>
/// À l'ouverture du menu des réglages de partie, affiche directement les réglages du mod au
/// lieu de ceux du jeu de base (un clic de moins sur la flèche « mod suivant » de MiraAPI).
/// Les réglages du jeu de base restent accessibles par les mêmes flèches.
/// </summary>
/// <remarks>
/// MiraAPI range les réglages par mod : le n° 0 est le jeu de base, les suivants sont les mods
/// qui ont des réglages. On avance avec sa propre commande « mod suivant » jusqu'au nôtre :
/// MiraAPI met ainsi lui-même son affichage à jour.
/// </remarks>
[HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Start))]
public static class ModSettingsFirst
{
    public static void Postfix(GameSettingMenu __instance)
    {
        Coroutines.Start(CoShowModSettings(__instance));
    }

    private static IEnumerator CoShowModSettings(GameSettingMenu menu)
    {
        // Une image plus tard : le jeu et MiraAPI ont alors fini de mettre le menu en place.
        yield return null;
        if (menu == null) yield break;

        try
        {
            var state = MenuState.Instance;
            if (state == null)
            {
                ProjetMogusPlugin.Logger.LogWarning("Menu des réglages : état de MiraAPI introuvable, le menu reste sur les réglages du jeu de base.");
                yield break;
            }

            // Un tour complet au plus : après le dernier mod, MiraAPI revient au jeu de base (n° 0).
            var modCount = MenuState.ModCount;
            for (var step = 0; step <= modCount; step++)
            {
                if (IsOurs(state))
                {
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Menu des réglages : ouvert sur les réglages du mod (n° {state.CurrentModIdx} sur {modCount} mods avec réglages, onglet {state.CurrentMenu}).");
                    yield break;
                }

                state.NextMod();
            }

            ProjetMogusPlugin.Logger.LogWarning(
                $"Menu des réglages : le mod n'est pas dans la liste de MiraAPI ({modCount} mods avec réglages), le menu reste sur les réglages du jeu de base.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Menu des réglages : passage aux réglages du mod impossible : {exception.Message}");
        }
    }

    private static bool IsOurs(MenuState state) =>
        state.CurrentModIdx > 0 && state.CurrentMod.PluginId == ProjetMogusPlugin.Id;
}
