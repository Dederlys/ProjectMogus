using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using ProjetMogus.Features.Roles.Ninja;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Chameleon;

/// <summary>
/// Transparence des Caméléons, calculée chez chaque joueur : chacun suit depuis quand chaque
/// porteur est immobile (d'après sa position reçue du réseau) et règle son opacité avec la
/// fonction du jeu pour le Fantôme, comme l'invisibilité du Ninja. Aucun message réseau.
/// Les décisions suivent <see cref="ChameleonRules"/>.
/// </summary>
[HarmonyPatch]
public static class ChameleonState
{
    // En dessous de ce déplacement entre deux images, le joueur est tenu pour immobile.
    private const float MoveThreshold = 0.005f;

    // Les porteurs sont relevés quatre fois par seconde, et eux seuls sont suivis à chaque image :
    // la question posée à MiraAPI (HasModifier) crée deux objets par joueur, et la plupart des
    // parties n'ont aucun Caméléon. Un modificateur donné ou retiré est donc vu 0,25 s plus tard
    // au plus.
    private const float CarriersEvery = 0.25f;

    private static readonly Dictionary<byte, (Vector2 Position, float StillSince)> Tracked = new();
    private static readonly HashSet<byte> Faded = new();
    private static readonly List<PlayerControl> Carriers = new();
    private static float _nextCarriers;

    private static bool _failed;
    // Écran qui arrêtait le temps d'immobilité à l'image précédente : pour le dire une fois au journal.
    private static string? _pausedBy;

    private static ChameleonOptions Options => OptionGroupSingleton<ChameleonOptions>.Instance;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Tracked.Clear();
        Faded.Clear();
        Carriers.Clear();
        _nextCarriers = 0f;
        _failed = false;
        _pausedBy = null;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Hors partie (salon, écran de fin) : les numéros de joueur vont changer, rien n'est gardé.
        if (ShipStatus.Instance == null)
        {
            if (Tracked.Count > 0) Tracked.Clear();
            if (Faded.Count > 0) Faded.Clear();
            if (Carriers.Count > 0) Carriers.Clear();
            _nextCarriers = 0f;
            return;
        }

        if (_failed) return;

        try
        {
            if (Time.time >= _nextCarriers)
            {
                _nextCarriers = Time.time + CarriersEvery;
                FindCarriers();
            }

            // Aucun Caméléon dans la partie : rien d'autre n'est lu.
            if (Carriers.Count == 0)
            {
                _pausedBy = null;
                return;
            }

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var inIntro = IntroScreen.IsShowing;
            var inMeeting = MeetingHud.Instance != null || ExileController.Instance != null;
            var hold = Options.HoldTime;
            var fade = Options.FadeTime;
            var minimum = Options.MinVisibility / 100f;

            foreach (var player in Carriers)
            {
                // Parti depuis le dernier relevé : son personnage n'existe plus.
                if (player == null || player.Data == null || player.cosmetics == null) continue;
                var id = player.PlayerId;
                var alive = !player.Data.IsDead && !player.Data.Disconnected;
                if (!ChameleonRules.IsTracked(alive, inIntro, inMeeting, player.inVent, NinjaEffects.IsVanished(id)))
                {
                    // Le chronomètre repart de zéro après l'introduction, une réunion, un évent, une invisibilité.
                    Tracked.Remove(id);
                    if (Faded.Remove(id) && !NinjaEffects.IsVanished(id))
                    {
                        // Mort pendant qu'il était effacé : le jeu refait son corps de fantôme, pas son nom de couleur.
                        if (alive) Show(player, 1f);
                        else PlayerFade.SetColorName(player, 1f);
                    }

                    continue;
                }

                Vector2 position = player.transform.position;
                if (!Tracked.TryGetValue(id, out var seen) || Vector2.Distance(seen.Position, position) > MoveThreshold)
                {
                    seen = (position, Time.time);
                }

                Tracked[id] = (position, seen.StillSince);

                var visibility = ChameleonRules.Visibility(Time.time - seen.StillSince, hold, fade, minimum);
                var shown = ChameleonRules.ShownTo(visibility, id == local.PlayerId, local.Data.IsDead);
                if (shown >= 1f)
                {
                    if (Faded.Remove(id))
                    {
                        Show(player, 1f);
                        ProjetMogusPlugin.Logger.LogInfo($"Caméléon : {player.Data.PlayerName} a bougé ; de nouveau visible.");
                    }

                    continue;
                }

                if (Faded.Add(id))
                {
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Caméléon : {player.Data.PlayerName} est immobile depuis {hold:0.#} s ; il s'efface en {fade:0.##} s jusqu'à {minimum * 100f:0} % " +
                        $"(vu d'ici à {ChameleonRules.ShownTo(minimum, id == local.PlayerId, local.Data.IsDead) * 100f:0} % au plus bas).");
                }

                Show(player, shown);
            }

            NotePause(inIntro ? "introduction" : inMeeting ? "réunion" : null, Carriers.Count, hold);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Caméléon : transparence abandonnée pour cette partie : {exception}");
        }
    }

    // Relevé des porteurs, morts compris (leur état est remis par le suivi). Un joueur qui n'a
    // pas, ou plus, le modificateur n'est plus suivi.
    private static void FindCarriers()
    {
        Carriers.Clear();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null || player.cosmetics == null) continue;

            if (player.HasModifier<ChameleonModifier>())
            {
                Carriers.Add(player);
                continue;
            }

            // Modificateur retiré pendant qu'il était effacé (outil de test) : il redevient visible.
            var id = player.PlayerId;
            Tracked.Remove(id);
            if (Faded.Remove(id) && !NinjaEffects.IsVanished(id)) Show(player, 1f);
        }
    }

    // Une ligne quand l'introduction ou une réunion arrête le temps d'immobilité, une quand il
    // repart : de quoi vérifier au journal que personne ne s'efface pendant ces écrans.
    private static void NotePause(string? pausedBy, int carriers, float hold)
    {
        if (pausedBy == _pausedBy) return;

        var before = _pausedBy;
        _pausedBy = pausedBy;
        if (carriers == 0) return;

        ProjetMogusPlugin.Logger.LogInfo(pausedBy != null
            ? $"Caméléon : {pausedBy} à l'écran, {carriers} porteur(s) visibles, temps d'immobilité arrêté."
            : $"Caméléon : {before} finie, le temps d'immobilité repart de zéro ; personne ne s'efface avant {hold:0.#} s.");
    }

    // Le pseudo et le nom de couleur suivent le corps.
    private static void Show(PlayerControl player, float alpha)
    {
        PlayerFade.Set(player, alpha, colorNameAlpha: alpha);
        var name = player.cosmetics.nameText;
        if (name == null) return;

        var color = name.color;
        if (Mathf.Abs(color.a - alpha) > 0.001f) name.color = new Color(color.r, color.g, color.b, alpha);
    }
}
