using System;
using System.Collections.Generic;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Au début de chaque partie, chez chaque joueur : tous les boutons du mod partent sur leur
/// premier délai (<see cref="ButtonStartRules"/>). Sans cela, ils gardent ce qui restait de la
/// partie précédente, et les réglages « premier délai » ne servent qu'à la première partie du salon.
/// </summary>
[RegisterEventContainer]
public static class ButtonStart
{
    [RegisterEvent]
    public static void OnRoundStart(RoundStartEvent e)
    {
        if (!ButtonStartRules.SetsFirstCooldowns(e.TriggeredByIntro)) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            var role = local != null && local.Data != null ? local.Data.Role : null;
            var mine = new List<string>();
            var others = 0;
            foreach (var button in CustomButtonManager.Buttons)
            {
                if (button == null) continue;

                var before = button.Timer;
                // Un effet resté en cours de la partie d'avant est d'abord arrêté.
                if (button.EffectActive) button.ResetCooldownAndOrEffect();

                var first = ButtonStartRules.FirstTimer(button.InitialCooldown);
                button.SetTimer(first);
                if (role != null && button.Enabled(role)) mine.Add($"{button.GetType().Name} {first:0.#} s (il restait {Math.Max(before, 0f):0.#} s)");
                else others++;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                "Début de partie : les boutons du mod partent sur leur premier délai (sinon ils gardent ce qui restait de la partie d'avant) ; " +
                $"boutons du joueur local : {(mine.Count > 0 ? string.Join(", ", mine) : "aucun")} ; {others} autre(s) bouton(s) remis de même.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Début de partie : premiers délais des boutons non posés : {exception}");
        }
    }
}
