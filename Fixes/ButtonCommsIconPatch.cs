using System;
using HarmonyLib;
using MiraAPI.Hud;
using UnityEngine;

namespace ProjetMogus.Fixes;

/// <summary>
/// Pendant un sabotage des communications, les boutons du mod portaient le symbole
/// « communications coupées » du jeu (Pyromane, Vautour, « Rôle », « Fin »…) alors qu'ils
/// marchaient : vu le 19 décembre à six, reproduit le 20 décembre 2026.
/// </summary>
/// <remarks>
/// MiraAPI fabrique chaque bouton en copiant le bouton de rôle du jeu (<c>AbilityButton</c>). La
/// copie garde le comportement du jeu, qui allume son objet <c>commsDown</c> chez un joueur dont
/// les communications sont coupées ; MiraAPI n'y touche pas. Nos rôles ne sont pas bloqués par ce
/// sabotage (Better Other Roles non plus) : le symbole mentait.
/// L'objet n'est ni éteint (le jeu le rallumerait) ni détruit (le jeu s'en sert encore) : il est
/// réduit à une taille nulle, une fois, à la création du bouton.
/// </remarks>
[HarmonyPatch]
public static class ButtonCommsIconPatch
{
    // Après le postfix de MiraAPI (priorité normale), qui crée les boutons à chaque nouvelle
    // interface de jeu (salon, puis partie).
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    public static void AfterHudStart()
    {
        try
        {
            var ours = typeof(ButtonCommsIconPatch).Assembly;
            var total = 0;
            var hidden = 0;
            var notCreated = 0;
            var withoutIcon = 0;

            foreach (var button in CustomButtonManager.Buttons)
            {
                if (button == null || button.GetType().Assembly != ours) continue;
                total++;

                var unityButton = button.Button;
                if (unityButton == null)
                {
                    notCreated++;
                    continue;
                }

                var ability = unityButton.TryCast<AbilityButton>();
                var icon = ability != null ? ability.commsDown : null;
                if (icon == null)
                {
                    withoutIcon++;
                    continue;
                }

                icon.transform.localScale = Vector3.zero;
                hidden++;
            }

            if (notCreated > 0)
            {
                // MiraAPI ne crée plus ses boutons avant ce patch : l'ordre supposé a changé.
                ProjetMogusPlugin.Logger.LogError(
                    $"Boutons du mod : {notCreated} bouton(s) sur {total} pas encore créé(s) par MiraAPI à l'ouverture de l'interface ; " +
                    "ils garderont le symbole des communications coupées pendant ce sabotage.");
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Boutons du mod : symbole des communications coupées retiré de {hidden} bouton(s) sur {total} " +
                $"(le jeu l'affichait sur toute copie de son bouton de rôle){(withoutIcon > 0 ? $" ; {withoutIcon} sans ce symbole" : string.Empty)}.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Boutons du mod : symbole des communications coupées non retiré : {exception}");
        }
    }
}
