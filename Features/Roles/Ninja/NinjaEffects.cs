using System;
using System.Collections;
using MiraAPI.GameOptions;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Ce que tous les joueurs voient d'un assassinat du Ninja : la trace laissée au départ et à
/// l'arrivée, et son invisibilité. Le jeu du Ninja envoie un message à tous (Reactor) ; chaque
/// joueur dessine alors la trace et règle l'opacité du Ninja d'après ce qu'il a le droit de
/// voir (<see cref="NinjaRules.InvisibleAlpha"/>).
/// </summary>
public static class NinjaEffects
{
    /// <summary>Pose une trace du Ninja à cet endroit, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.NinjaTrace)]
    public static void RpcNinjaTrace(this PlayerControl ninja, Vector2 position)
    {
        try
        {
            var options = OptionGroupSingleton<NinjaOptions>.Instance;
            var light = HasLightColor(ninja);
            ProjetMogus.Journal.GameJournal.Action("ninja_trace", ninja, null, ("x", position.x), ("y", position.y));
            ProjetMogusPlugin.Logger.LogInfo(
                $"Ninja : trace posée en ({position.x:0.0} ; {position.y:0.0}), {(light ? "blanche" : "noire")} au départ " +
                $"(couleur du Ninja {(light ? "claire" : "sombre")}), verte en {options.TraceColorFade:0} s, effacée après {options.TraceDuration:0} s.");
            // Chez le Ninja, la position est celle d'avant l'envoi ; chez les autres, celle que le
            // réseau a arrondie. La disposition du tas en est tirée (LeafHeapRules.Seed).
            var sentFromHere = ninja != null && ninja.AmOwner;
            Coroutines.Start(CoTrace(position, sentFromHere, light, options.TraceDuration, options.TraceColorFade));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Ninja : trace non posée : {exception}");
        }
    }

    /// <summary>Rend le Ninja invisible pour la durée réglée, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.NinjaVanish)]
    public static void RpcNinjaVanish(this PlayerControl ninja)
    {
        try
        {
            var seconds = OptionGroupSingleton<NinjaOptions>.Instance.InvisibleTime;
            if (seconds <= 0f)
            {
                ProjetMogusPlugin.Logger.LogInfo("Ninja : pas d'invisibilité (durée réglée à 0).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("ninja_vanish", ninja, null, ("seconds", seconds));

            var alpha = AlphaForLocalPlayer();
            ProjetMogusPlugin.Logger.LogInfo(
                $"Ninja : invisible pendant {seconds:0} s ; vu d'ici " +
                (alpha > 0f ? $"à {alpha * 100f:0} % (le joueur local est imposteur ou mort)." : "pas du tout (le joueur local est un vivant d'un autre camp)."));
            Coroutines.Start(CoVanish(ninja, seconds));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Ninja : invisibilité non appliquée : {exception}");
        }
    }

    // La trace : un tas de feuilles (LeafHeap), à peu près de la largeur d'un joueur, que la
    // couleur de la trace (blanc ou noir, puis vert) teinte. Les images viennent de Visuals.
    private static IEnumerator CoTrace(Vector2 position, bool sentFromHere, bool light, float duration, float colorFade)
    {
        var trace = new GameObject("ProjetMogusNinjaTrace");
        // Juste derrière les joueurs (GroundMarkRules) : la feuille la plus proche de l'écran est
        // à la profondeur d'une marque plate, le reste du tas derrière elle.
        trace.transform.position = new Vector3(position.x, position.y, GroundMarkRules.Depth(position.y, LeafHeapRules.Thickness));
        var view = Visuals.AddNinjaTrace(trace, position.x, position.y, sentFromHere);

        for (var elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            // Carte quittée : le jeu a déjà retiré la trace.
            if (trace == null) break;

            var color = NinjaRules.TraceColor(light, elapsed, duration, colorFade);
            view.SetColor(new Color(color.Red, color.Green, color.Blue, color.Alpha));
            yield return null;
        }

        view.Release();
        if (trace != null) UnityEngine.Object.Destroy(trace);
    }

    // Ninjas invisibles en ce moment : les autres effets d'opacité (Caméléon) leur laissent la main.
    // Noté par heure de fin : une entrée oubliée (partie quittée en plein effet) s'éteint seule.
    private static readonly System.Collections.Generic.Dictionary<byte, float> VanishedUntil = new();

    /// <summary>Vrai si ce joueur est en ce moment rendu invisible par l'assassinat du Ninja.</summary>
    public static bool IsVanished(byte playerId) =>
        VanishedUntil.TryGetValue(playerId, out var until) && Time.time < until && MeetingHud.Instance == null;

    private static IEnumerator CoVanish(PlayerControl ninja, float seconds)
    {
        // Une image de marge : le Caméléon ne reprend la main qu'après le retour à l'opacité entière.
        VanishedUntil[ninja.PlayerId] = Time.time + seconds + 0.1f;

        // Réappliqué à chaque image : le jeu touche lui-même à l'apparence (évents, animations).
        // Une réunion met fin à l'invisibilité.
        for (var elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
        {
            if (ninja == null || ninja.cosmetics == null) yield break;
            if (MeetingHud.Instance != null) break;

            SetAppearance(ninja, AlphaForLocalPlayer(), nameVisible: false);
            yield return null;
        }

        if (ninja != null && ninja.cosmetics != null) SetAppearance(ninja, 1f, nameVisible: true);
    }

    private static void SetAppearance(PlayerControl ninja, float alpha, bool nameVisible)
    {
        // Pseudo et nom de couleur cachés à tous, même à ceux qui devinent encore le Ninja.
        PlayerFade.Set(ninja, alpha, colorNameAlpha: nameVisible ? 1f : 0f);
        var name = ninja.cosmetics.nameText;
        if (name != null && name.gameObject.activeSelf != nameVisible) name.gameObject.SetActive(nameVisible);
    }

    private static float AlphaForLocalPlayer()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null) return 0f;

        var role = local.Data.Role;
        return NinjaRules.InvisibleAlpha(role != null && role.IsImpostor, local.Data.IsDead);
    }

    private static bool HasLightColor(PlayerControl ninja)
    {
        var outfit = ninja != null && ninja.Data != null ? ninja.Data.DefaultOutfit : null;
        var colors = Palette.PlayerColors;
        if (outfit == null || colors == null || outfit.ColorId < 0 || outfit.ColorId >= colors.Length) return false;

        var color = colors[outfit.ColorId];
        return NinjaRules.IsLightColor(color.r, color.g, color.b);
    }
}
