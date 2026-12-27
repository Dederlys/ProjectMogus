using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Lighter;
using ProjetMogus.Ui;
using Reactor.Networking.Attributes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Trickster;

/// <summary>
/// Les boîtes du Farceur, chez tous les joueurs. Chaque boîte posée est annoncée à tous
/// (message Reactor). À la fin de la réunion qui suit la troisième, chaque joueur en fait de
/// vrais évents, copies d'un évent de la carte, reliés en boucle, que seul le Farceur peut
/// emprunter. La coupure des lumières est annoncée de même : pendant sa durée, le rayon de
/// vision des joueurs qui ne sont pas imposteurs tombe au minimum, en une seconde, puis revient de même.
/// Les décisions suivent <see cref="TricksterRules"/>.
/// </summary>
[HarmonyPatch]
public static class TricksterState
{
    // L'image entière fait presque la taille d'un joueur : jugée trop grosse en jeu par
    // l'utilisateur le 7 décembre 2026. À 0,6, le dessin fait environ 0,44 x 0,50 unité.
    private const float BoxScale = 0.6f;
    // Du centre de l'image au bas du dessin, à l'échelle 1.
    private const float BoxCenterToBottom = 0.39f;
    // Le bas de la boîte, un peu sous l'endroit de la pose.
    private const float BoxBottom = -0.09f;

    private static readonly List<(Vector2 Position, GameObject? Object, SpriteRenderer? Renderer)> Boxes = new();
    private static readonly HashSet<int> BoxVentIds = new();
    private static readonly List<Vent> BoxVents = new();
    // Évents de boîte déjà expliqués au journal : acceptés malgré un obstacle, ou désignés au bouton par le mod.
    private static readonly HashSet<int> WallLogged = new();
    private static readonly HashSet<int> TargetLogged = new();
    private static bool _ventFailed;

    private static bool _converted;
    // Boîtes converties : « Lumières » doit prendre la place de « Boîte » à la reprise de la manche.
    private static bool _refreshHud;
    // Coupure des lumières : annoncée une seule fois par partie. La durée est celle du début.
    private static bool _lightsUsed;
    private static float _lightsCutAt;
    private static float _lightsDuration;
    private static bool _lightsBackLogged;
    private static bool _failed;
    private static bool _darkLogged;

    private static TricksterOptions Options => OptionGroupSingleton<TricksterOptions>.Instance;

    /// <summary>Nombre de boîtes déjà posées.</summary>
    public static int Placed => Boxes.Count;

    /// <summary>Endroit où la boîte de ce rang a été posée (rang de 0 à <see cref="Placed"/> - 1).</summary>
    public static Vector2 BoxPosition(int index) => Boxes[index].Position;

    /// <summary>Vrai si cet évent est une boîte du Farceur devenue évent (jamais un évent de la carte).</summary>
    public static bool IsBoxVent(Vent vent) => BoxVentIds.Count > 0 && vent != null && BoxVentIds.Contains(vent.Id);

    /// <summary>Vrai une fois les boîtes devenues des évents.</summary>
    public static bool Converted => _converted;

    /// <summary>Vrai une fois les lumières coupées dans cette partie.</summary>
    public static bool LightsUsed => _lightsUsed;

    /// <summary>Noir de la coupure en cours, de 0 (aucun) à 1 (complet).</summary>
    public static float Darkness => _lightsUsed ? TricksterRules.Darkness(Time.time - _lightsCutAt, _lightsDuration) : 0f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Forget();
        _ventFailed = false;
        _failed = false;
        SetLightsUses(1);
    }

    // Boîtes, évents de boîte et coupure des lumières ne vivent que le temps d'une partie. Gardés
    // jusqu'au départ de la carte suivante, ils valaient encore pendant sa première image : boîtes
    // redessinées à leur ancien emplacement, évents de la nouvelle carte refusés s'ils portaient
    // le numéro d'une ancienne boîte (revue du 26 décembre 2026). Oubliés dès le salon.
    private static void Forget()
    {
        var had = Boxes.Count > 0 || BoxVentIds.Count > 0 || _lightsUsed;
        foreach (var box in Boxes)
        {
            if (box.Object != null) Object.Destroy(box.Object);
        }

        // Les évents créés appartiennent à la carte précédente : elle les a emportés avec elle.
        Boxes.Clear();
        BoxVentIds.Clear();
        BoxVents.Clear();
        WallLogged.Clear();
        TargetLogged.Clear();
        _converted = false;
        _refreshHud = false;
        _lightsUsed = false;
        _lightsBackLogged = false;
        _darkLogged = false;
        if (had) ProjetMogusPlugin.Logger.LogInfo("Farceur : boîtes, évents de boîte et coupure des lumières de la partie finie oubliés.");
    }

    // Compteur du bouton « Lumières » : remis à 1 en début de partie, à 0 chez tous après la
    // coupure (un Voleur qui prend le rôle ensuite ne peut pas recommencer).
    private static void SetLightsUses(int uses)
    {
        try
        {
            CustomButtonSingleton<TricksterLightsButton>.Instance.SetUses(uses);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Farceur : compteur du bouton Lumières non mis à {uses} : {exception}");
        }
    }

    /// <summary>Le Farceur pose une boîte à cet endroit, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.TricksterBox)]
    public static void RpcTricksterBox(this PlayerControl trickster, Vector2 position)
    {
        try
        {
            var alive = trickster.Data != null && !trickster.Data.IsDead;
            if (!TricksterRules.AcceptsBox(TricksterRole.Is(trickster.Data), alive, Boxes.Count, MeetingHud.Instance != null))
            {
                ProjetMogusPlugin.Logger.LogWarning($"Farceur : boîte de {NameOf(trickster)} refusée (pas le Farceur vivant, réunion en cours, ou boîtes déjà toutes posées).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("box_placed", trickster, null, ("x", position.x), ("y", position.y));

            Boxes.Add((position, null, null));
            ProjetMogusPlugin.Logger.LogInfo(
                $"Farceur : boîte {Boxes.Count} sur {TricksterRules.BoxCount} posée par {NameOf(trickster)} en ({position.x:0.0} ; {position.y:0.0})" +
                (Boxes.Count == TricksterRules.BoxCount ? " ; elles deviendront des évents à la fin de la prochaine réunion." : "."));

            // Dernière boîte : MiraAPI doit relire quels boutons afficher, « Boîte » disparaît.
            if (Boxes.Count == TricksterRules.BoxCount) _refreshHud = true;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Farceur : boîte non posée : {exception}");
        }
    }

    /// <summary>Le Farceur coupe les lumières pour la durée réglée, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.TricksterLights)]
    public static void RpcTricksterLights(this PlayerControl trickster)
    {
        if (!TricksterRules.AcceptsLights(TricksterRole.Is(trickster.Data), _converted, _lightsUsed))
        {
            ProjetMogusPlugin.Logger.LogWarning(
                $"Farceur : coupure des lumières de {NameOf(trickster)} refusée (pas le Farceur, boîtes pas encore devenues des évents, ou lumières déjà coupées dans cette partie).");
            return;
        }

        _lightsUsed = true;
        ProjetMogus.Journal.GameJournal.Action("trickster_lights", trickster);
        _lightsCutAt = Time.time;
        _lightsDuration = Options.LightsDuration;
        _darkLogged = false;
        _lightsBackLogged = false;
        SetLightsUses(0);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Farceur : {NameOf(trickster)} coupe les lumières pour {_lightsDuration:0.#} s (seule fois de la partie) ; noir complet en {TricksterRules.LightsFade:0.#} s " +
            "pour les joueurs qui ne sont pas imposteurs, retour progressif à la fin.");
    }

    // Un évent né d'une boîte n'est utilisable que par le Farceur. En tout dernier : le postfix
    // de MiraAPI sur Vent.CanUse (VentCanUsePatch) réécrit canUse et couldUse en entier, il
    // effacerait un blocage posé avant lui.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(Vent), nameof(Vent.CanUse))]
    public static void AfterVentCanUse(Vent __instance, NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (BoxVentIds.Count == 0 || !BoxVentIds.Contains(__instance.Id)) return;
        if (!TricksterRules.CanUseBoxVent(TricksterRole.Is(pc)))
        {
            canUse = false;
            couldUse = false;
            __result = float.MaxValue;
            return;
        }

        // Le Farceur : le jeu refuse un évent dès que quelque chose se trouve entre lui et l'évent.
        // Une boîte est posée là où il se tenait : être à portée suffit.
        if (canUse || _ventFailed) return;

        try
        {
            var player = pc != null ? pc.Object : null;
            if (player == null || player.Collider == null) return;

            Vector2 center = player.Collider.bounds.center;
            Vector2 position = __instance.transform.position;
            var distance = Vector2.Distance(center, position);
            // Comme le jeu : vivant, et libre de bouger ou déjà dans un évent.
            var able = couldUse && !pc!.IsDead && (player.CanMove || player.inVent);
            if (!TricksterRules.ReachesBoxVent(able, distance, __instance.UsableDistance)) return;

            canUse = true;
            __result = distance;
            if (!WallLogged.Add(__instance.Id)) return;

            var between = new List<string>();
            foreach (var hit in Physics2D.LinecastAll(center, position, Constants.ShipOnlyMask))
            {
                var collider = hit.collider;
                if (collider == null || collider == player.Collider) continue;

                between.Add($"{collider.name} (couche {LayerMask.LayerToName(collider.gameObject.layer)}{(collider.isTrigger ? ", zone de contact" : string.Empty)})");
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Farceur : le jeu refusait l'évent n° {__instance.Id} (boîte en ({position.x:0.0} ; {position.y:0.0})) à {NameOf(player)}, pourtant à {distance:0.00} de lui " +
                $"(portée {__instance.UsableDistance:0.00}) ; entre les deux : {(between.Count > 0 ? string.Join(", ", between) : "rien trouvé sur la couche des murs")}. " +
                "Accepté quand même : la boîte a été posée là où il se tenait. (Dit une fois par boîte.)");
        }
        catch (Exception exception)
        {
            _ventFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Farceur : portée de l'évent de boîte non recalculée, règle du jeu gardée pour cette partie : {exception}");
        }
    }

    // Chez le Farceur : si le jeu ne propose aucun évent alors qu'il est à portée d'une de ses
    // boîtes (ou dedans), le bouton « Évent » la reçoit pour cible. Le jeu choisit sa cible parmi
    // les objets utilisables qu'il trouve autour du joueur, dans un tableau de taille fixe.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    public static void AfterPlayerFixedUpdate(PlayerControl __instance)
    {
        if (!_converted || _ventFailed || BoxVents.Count == 0 || !__instance.AmOwner) return;

        try
        {
            var data = __instance.Data;
            if (data == null || data.IsDead || MeetingHud.Instance != null || !TricksterRole.Is(data)) return;

            var hud = HudManager.Instance;
            var button = hud != null ? hud.ImpostorVentButton : null;
            if (button == null) return;

            Vent? best = null;
            var bestDistance = float.MaxValue;
            foreach (var vent in BoxVents)
            {
                if (vent == null) continue;

                var distance = vent.CanUse(data, out var canUse, out _);
                if (!canUse || distance >= bestDistance) continue;

                best = vent;
                bestDistance = distance;
            }

            if (!TricksterRules.TakesVentTarget(best != null, button.currentTarget != null)) return;

            button.SetTarget(best);
            if (!TargetLogged.Add(best!.Id)) return;

            var around = Physics2D.OverlapCircleAll(__instance.GetTruePosition(), __instance.MaxReportDistance, Constants.Usables);
            var slots = __instance.hitBuffer != null ? __instance.hitBuffer.Length : 0;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Farceur : le jeu ne proposait pas l'évent n° {best.Id} à {NameOf(__instance)}, pourtant à {bestDistance:0.00} de lui{(__instance.inVent ? " (il est dans un évent)" : string.Empty)} ; " +
                $"{(around != null ? around.Length : 0)} objet(s) utilisable(s) dans un rayon de {__instance.MaxReportDistance:0.0}, pour un tableau du jeu de {slots} place(s). " +
                "Le mod le désigne au bouton « Évent ». (Dit une fois par boîte.)");
        }
        catch (Exception exception)
        {
            _ventFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Farceur : évent de boîte non désigné au bouton, choix du jeu gardé pour cette partie : {exception}");
        }
    }

    // Coupure en cours : les joueurs qui ne sont pas imposteurs voient au minimum.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CalculateLightRadius))]
    public static void AfterLightRadius(ShipStatus __instance, NetworkedPlayerInfo player, ref float __result)
    {
        if (player == null || !_lightsUsed || _lightsBackLogged) return;

        var darkness = Darkness;
        if (darkness <= 0f && Time.time > _lightsCutAt + _lightsDuration)
        {
            _lightsBackLogged = true;
            ProjetMogusPlugin.Logger.LogInfo("Farceur : lumières entièrement revenues.");
            return;
        }

        // L'Éclaireur n'est pas réduit au minimum : son propre postfix traite la coupure comme des lumières éteintes.
        var role = player.Role;
        if (!TricksterRules.LowersVisionToMinimum(darkness, role != null && role.IsImpostor, player.IsDead, LighterRole.Is(player))) return;

        var options = GameOptionsManager.Instance != null ? GameOptionsManager.Instance.CurrentGameOptions : null;
        var dark = __instance.MinLightRadius * (options != null ? options.GetFloat(FloatOptionNames.CrewLightMod) : 1f);
        if (dark >= __result) return;

        if (!_darkLogged)
        {
            _darkLogged = true;
            ProjetMogusPlugin.Logger.LogInfo($"Farceur : lumières coupées, rayon de vision de {player.PlayerName} : {__result:0.00} vers {dark:0.00} en {TricksterRules.LightsFade:0.#} s.");
        }

        __result = TricksterRules.DimmedRadius(__result, dark, darkness);
    }

    // Chez tous : les boîtes se montrent selon ce que chacun a le droit de voir.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate(HudManager __instance)
    {
        // Hors partie (salon, écran de fin) : tout est oublié tout de suite, même après un abandon.
        if (ShipStatus.Instance == null)
        {
            if (Boxes.Count > 0 || BoxVentIds.Count > 0 || BoxVents.Count > 0 || _converted || _lightsUsed) Forget();
            return;
        }

        if (_failed || Boxes.Count == 0) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var opacity = TricksterRules.BoxOpacity(TricksterRole.Is(local.Data), local.Data.IsDead, _converted);
            for (var index = 0; index < Boxes.Count; index++)
            {
                var (position, box, renderer) = Boxes[index];
                if (box == null)
                {
                    if (opacity <= 0f) continue;

                    box = new GameObject("ProjetMogusBox");
                    // Posée au sol : le bas de l'image est à l'endroit de la pose.
                    box.transform.localScale = new Vector3(BoxScale, BoxScale, 1f);
                    box.transform.position = new Vector3(
                        position.x, position.y + BoxBottom + (BoxCenterToBottom * BoxScale), (position.y / 1000f) + 0.0015f);
                    renderer = box.AddComponent<SpriteRenderer>();
                    renderer.sprite = Visuals.BoxOnMap.LoadAsset();
                    Boxes[index] = (position, box, renderer);
                }

                var show = opacity > 0f;
                if (box.activeSelf != show) box.SetActive(show);
                if (show && renderer != null && Mathf.Abs(renderer.color.a - opacity) > 0.001f) renderer.color = new Color(1f, 1f, 1f, opacity);
            }

            // Une fois, à la reprise de la manche : MiraAPI relit alors quels boutons afficher.
            if (_refreshHud && local.Data.Role != null && MeetingHud.Instance == null && local.CanMove)
            {
                _refreshHud = false;
                if (TricksterRole.Is(local.Data))
                {
                    __instance.SetHudActive(local, local.Data.Role, true);
                    ProjetMogusPlugin.Logger.LogInfo(_converted
                        ? "Farceur : les boîtes sont des évents, le bouton « Lumières » apparaît."
                        : "Farceur : dernière boîte posée, le bouton « Boîte » disparaît ; « Lumières » viendra après la prochaine réunion.");
                }
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Farceur : affichage des boîtes abandonné pour cette partie : {exception}");
        }
    }

    private static string NameOf(PlayerControl player) =>
        player.Data != null ? player.Data.PlayerName : $"joueur {player.PlayerId}";

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Fin de réunion : les trois boîtes deviennent des évents reliés en boucle.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            if (!TricksterRules.ConvertsAtMeetingEnd(Boxes.Count, _converted)) return;

            try
            {
                var ship = ShipStatus.Instance;
                if (ship == null || ship.AllVents == null || ship.AllVents.Length == 0)
                {
                    ProjetMogusPlugin.Logger.LogWarning("Farceur : pas d'évent sur cette carte à copier ; les boîtes restent des boîtes.");
                    return;
                }

                var template = ship.AllVents[0];
                var nextId = 0;
                foreach (var vent in ship.AllVents)
                {
                    if (vent != null && vent.Id >= nextId) nextId = vent.Id + 1;
                }

                var made = new List<Vent>();
                for (var index = 0; index < Boxes.Count; index++)
                {
                    var position = Boxes[index].Position;
                    var vent = Object.Instantiate(template, template.transform.parent);
                    vent.name = $"ProjetMogusBoxVent{index + 1}";
                    vent.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) + 0.002f);
                    vent.Id = nextId + index;
                    vent.Left = null;
                    vent.Right = null;
                    vent.Center = null;
                    // L'évent garde son fonctionnement mais pas son dessin : c'est la boîte qu'on voit.
                    if (vent.myRend != null) vent.myRend.enabled = false;
                    BoxVentIds.Add(vent.Id);
                    BoxVents.Add(vent);
                    made.Add(vent);
                }

                for (var index = 0; index < made.Count; index++)
                {
                    var (left, right) = TricksterRules.Links(index, made.Count);
                    made[index].Left = made[left];
                    made[index].Right = made[right];
                }

                var all = new List<Vent>();
                foreach (var vent in ship.AllVents) all.Add(vent);
                all.AddRange(made);
                ship.AllVents = new Il2CppReferenceArray<Vent>(all.ToArray());

                _converted = true;
                _refreshHud = true;
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Farceur : fin de réunion, les {made.Count} boîtes deviennent des évents (numéros {nextId} à {nextId + made.Count - 1}), reliés en boucle, " +
                    "visibles de tous, utilisables par le Farceur seul ; il peut maintenant couper les lumières.");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Farceur : boîtes non converties en évents : {exception}");
            }
        }
    }
}
