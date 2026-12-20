using System;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Ce qui touche à la marque et au bouton du Ninja en dehors de ses clics : la marque s'efface
/// à la fin de chaque réunion et à chaque nouvelle partie ; un meurtre normal du Ninja (bouton
/// Tuer du jeu) remet son bouton de marquage à son délai complet, en gardant la marque.
/// </summary>
[RegisterEventContainer]
public static class NinjaEvents
{
    [RegisterEvent]
    public static void OnEndMeeting(EndMeetingEvent e) => NinjaButton.ClearMark("fin de réunion");

    [RegisterEvent]
    public static void OnAfterMurder(AfterMurderEvent e)
    {
        try
        {
            var killer = e.Source;
            if (killer == null || !killer.AmOwner || !NinjaRole.Is(killer.Data)) return;

            if (NinjaButton.Striking)
            {
                // L'assassinat lui-même : le bouton a déjà relancé son délai.
                NinjaButton.Striking = false;
                return;
            }

            var cooldown = OptionGroupSingleton<NinjaOptions>.Instance.MarkCooldown;
            CustomButtonSingleton<NinjaButton>.Instance.SetTimer(cooldown);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Ninja : meurtre normal, le bouton de marquage repart à son délai complet ({cooldown:0.#} s) ; " +
                (NinjaButton.Marked != null ? "la marque est gardée." : "pas de marque en cours."));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Ninja : délai du bouton non relancé après un meurtre : {exception}");
        }
    }

    /// <summary>
    /// Patch du jeu. Dans une classe à part : depuis MiraAPI 0.6.2, une classe qui porte un
    /// attribut Harmony n'est plus lue pour les évènements (ceux d'au-dessus ne seraient plus appelés).
    /// </summary>
    [HarmonyPatch]
    public static class Patches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
        public static void AfterShipStart() => NinjaButton.ClearMark("nouvelle partie");
    }
}
