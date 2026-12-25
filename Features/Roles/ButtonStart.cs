using System;
using System.Collections.Generic;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Hud;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Au début de chaque partie, chez chaque joueur, à la fin de l'intro : tous les boutons du mod
/// partent sur le délai de début de partie de Better Other Roles (<see cref="ButtonStartRules"/>) :
/// dix secondes, ou leur propre premier délai entamé par l'intro. Sans cela, ils gardent ce qui
/// restait de la partie précédente.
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

                var own = button is IOwnFirstCooldown;
                var first = ButtonStartRules.FirstTimer(own, button.InitialCooldown);
                button.SetTimer(first);
                if (role != null && button.Enabled(role))
                {
                    mine.Add(
                        $"{button.GetType().Name} {first:0.#} s ({(own ? $"premier délai propre de {button.InitialCooldown:0.#} s, moins {ButtonStartRules.IntroSeconds:0.#} s d'intro" : $"délai commun, délai réglé {button.Cooldown:0.#} s")} ; " +
                        $"il restait {Math.Max(before, 0f):0.#} s)");
                }
                else others++;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Début de partie : les boutons du mod partent comme dans Better Other Roles, {ButtonStartRules.AfterIntroSeconds:0.#} s après l'intro, ou sur leur premier délai propre entamé par l'intro " +
                "(sinon ils gardent ce qui restait de la partie d'avant) ; " +
                $"boutons du joueur local : {(mine.Count > 0 ? string.Join(", ", mine) : "aucun")} ; {others} autre(s) bouton(s) remis de même.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Début de partie : premiers délais des boutons non posés : {exception}");
        }
    }
}
