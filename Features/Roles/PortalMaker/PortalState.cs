using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Features.Roles.Ninja;
using ProjetMogus.Localization;
using Reactor.Networking.Attributes;
using Reactor.Utilities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.PortalMaker;

/// <summary>
/// Les deux portails, chez tous les joueurs. La pose est annoncée à tous (message Reactor) ; la
/// paire s'active à la fin de la réunion suivante. Un passage déplace le joueur par le message
/// de téléportation du jeu, puis est annoncé à tous pour le journal que le Faiseur reçoit dans
/// sa discussion à chaque réunion. Les décisions suivent <see cref="PortalRules"/>.
/// </summary>
[HarmonyPatch]
public static class PortalState
{
    private static readonly List<(Vector2 Position, GameObject? Object, SpriteRenderer? Renderer)> Portals = new();
    private static readonly List<(byte Player, float Time)> Journal = new();
    // Textes des deux boutons du Faiseur ; nul tant qu'ils sont à refaire.
    private static string[]? _labels;

    private static bool _active;
    private static bool _refreshHud;
    private static bool _failed;
    // Vrai pendant l'attente du joueur local devant un portail.
    private static bool _travelling;
    private static float _travelUntil;
    private static float _travelSeconds;
    // Délai avant le prochain passage du joueur local par « Utiliser » (le Faiseur a celui de ses boutons).
    private static float _useCooldown;
    // Joueurs en train de passer, chez tous : fin de l'animation du scanner, et s'ils étaient vivants au départ.
    private static readonly Dictionary<byte, (float Until, bool AliveAtStart)> Scanning = new();

    private static PortalMakerOptions Options => OptionGroupSingleton<PortalMakerOptions>.Instance;

    /// <summary>Nombre de portails déjà posés (0 à 2).</summary>
    public static int Placed => Portals.Count;

    /// <summary>Vrai une fois la paire posée et la réunion suivante finie : les portails s'empruntent.</summary>
    public static bool Active => _active;

    /// <summary>Vrai pendant l'attente du joueur local avant son passage.</summary>
    public static bool Waiting => _travelling;

    /// <summary>Décompte à montrer sur « Utiliser » : l'attente en cours, sinon le délai depuis le dernier passage.</summary>
    public static (float Left, float Total) UseTimer =>
        _travelling ? (Mathf.Max(0.01f, _travelUntil - Time.time), _travelSeconds) : (_useCooldown, Options.UseCooldown);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Forget();
        _failed = false;
    }

    // Les portails ne vivent que le temps d'une partie. Gardés jusqu'au départ de la carte
    // suivante, ils restaient actifs dans le salon : près de l'endroit d'un ancien portail,
    // « Utiliser » devenait « Entrer » et le joueur était envoyé aux coordonnées de l'autre
    // (revue du 26 décembre 2026, après le contour du Médecin resté d'une partie à l'autre).
    // Oubliés dès le salon.
    private static void Forget()
    {
        var count = Portals.Count;
        foreach (var portal in Portals)
        {
            if (portal.Object != null) Object.Destroy(portal.Object);
        }

        Portals.Clear();
        Journal.Clear();
        _labels = null;
        _active = false;
        _refreshHud = false;
        _travelling = false;
        _useCooldown = 0f;
        Scanning.Clear();
        if (count > 0) ProjetMogusPlugin.Logger.LogInfo($"Faiseur de portails : {count} portail(s) de la partie finie oublié(s) ; plus de passage possible.");
    }

    /// <summary>Le Faiseur pose un portail à cet endroit, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.PortalPlace)]
    public static void RpcPortalPlace(this PlayerControl maker, Vector2 position)
    {
        try
        {
            var alive = maker.Data != null && !maker.Data.IsDead;
            if (!PortalRules.AcceptsPlace(PortalMakerRole.Is(maker.Data), alive, Portals.Count, MeetingHud.Instance != null))
            {
                ProjetMogusPlugin.Logger.LogWarning($"Faiseur de portails : pose de {NameOf(maker.PlayerId)} refusée (pas le Faiseur vivant, réunion en cours, ou paire déjà posée).");
                return;
            }

            Portals.Add((position, null, null));
            ProjetMogus.Journal.GameJournal.Action("portal_placed", maker, null, ("x", position.x), ("y", position.y));
            _labels = null;
            // Paire posée : l'interface est rafraîchie pour retirer le bouton « Portail ».
            if (!PortalRules.CanStillPlace(Portals.Count)) _refreshHud = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Faiseur de portails : portail {Portals.Count} sur {PortalRules.PortalCount} posé par {NameOf(maker.PlayerId)} en ({position.x:0.0} ; {position.y:0.0}), bouton « {PlaceName(Portals.Count - 1)} »" +
                (Portals.Count == PortalRules.PortalCount ? " ; la paire s'activera à la fin de la prochaine réunion." : "."));
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Faiseur de portails : portail non posé : {exception}");
        }
    }

    /// <summary>Ce joueur vient d'emprunter les portails : noté chez tous, pour le journal du Faiseur.</summary>
    [MethodRpc((uint)ModRpc.PortalUse)]
    public static void RpcPortalUse(this PlayerControl traveller, byte destination)
    {
        Journal.Add((traveller.PlayerId, Time.time));
        ProjetMogus.Journal.GameJournal.Action("portal_used", traveller, null, ("destination", destination));
        ProjetMogusPlugin.Logger.LogInfo($"Faiseur de portails : {NameOf(traveller.PlayerId)} passe par les portails, arrivée au portail {destination + 1}.");
    }

    /// <summary>
    /// Ce joueur entre dans un portail et attend : chez tous, l'animation du scanner de
    /// l'infirmerie se joue sur lui, en accéléré et en violet, pendant ce temps.
    /// </summary>
    [MethodRpc((uint)ModRpc.PortalEnter)]
    public static void RpcPortalEnter(this PlayerControl traveller, float seconds)
    {
        try
        {
            var alive = traveller.Data != null && !traveller.Data.IsDead;
            if (!_active || !alive || seconds <= 0f || seconds > 10f || MeetingHud.Instance != null) return;

            var animations = traveller.MyPhysics != null ? traveller.MyPhysics.Animations : null;
            if (animations == null) return;

            Scanning[traveller.PlayerId] = (Time.time + seconds, alive);
            animations.PlayScanner(true, false, traveller.cosmetics != null && traveller.cosmetics.FlipX);
            foreach (var anim in animations.scannerAnims)
            {
                if (anim != null) anim.SetSpeed(PortalRules.ScanSpeed);
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Faiseur de portails : {NameOf(traveller.PlayerId)} entre dans un portail ; animation du scanner sur lui pendant {seconds:0.#} s, " +
                $"vitesse x{PortalRules.ScanSpeed:0.#}, en violet ({animations.scannerAnims.Length} anneau(x)).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Faiseur de portails : animation du passage non lancée : {exception}");
        }
    }

    // Après le jeu, qui vient de choisir l'image de chaque anneau du scanner : la même, en violet.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.LateUpdate))]
    public static void AfterPhysicsLateUpdate(PlayerPhysics __instance)
    {
        if (Scanning.Count == 0) return;

        var player = __instance.myPlayer;
        if (player == null || !Scanning.TryGetValue(player.PlayerId, out var scan)) return;

        try
        {
            var animations = __instance.Animations;
            var alive = player.Data != null && !player.Data.IsDead;
            if (animations == null || !PortalRules.ScanContinues(scan.Until - Time.time, scan.AliveAtStart, alive, MeetingHud.Instance != null))
            {
                Scanning.Remove(player.PlayerId);
                if (animations == null) return;

                animations.PlayScanner(false, !alive, false);
                foreach (var anim in animations.scannerAnims)
                {
                    if (anim != null) anim.SetSpeed(1f);
                }

                return;
            }

            foreach (var image in animations.scannersImages)
            {
                if (image == null) continue;

                var violet = ScannerSkin.Violet(image.sprite);
                if (violet != null && image.sprite != violet) image.sprite = violet;
            }
        }
        catch (Exception exception)
        {
            Scanning.Remove(player.PlayerId);
            ProjetMogusPlugin.Logger.LogError($"Faiseur de portails : animation du passage abandonnée : {exception}");
        }
    }

    private static string Describe(byte playerId, float secondsAgo)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        string who;
        if (Options.LogOnlyColor)
        {
            var outfit = info != null ? info.DefaultOutfit : null;
            var colors = Palette.PlayerColors;
            var light = false;
            if (outfit != null && colors != null && outfit.ColorId >= 0 && outfit.ColorId < colors.Length)
            {
                var color = colors[outfit.ColorId];
                light = NinjaRules.IsLightColor(color.r, color.g, color.b);
            }

            who = Texts.Get(light ? TextKeys.PortalLogLight : TextKeys.PortalLogDark);
        }
        else
        {
            who = NameOf(playerId);
        }

        return Options.LogTime
            ? Texts.Format(TextKeys.PortalLogTimed, ("%who%", who), ("%seconds%", Mathf.RoundToInt(secondsAgo).ToString()))
            : Texts.Format(TextKeys.PortalLogPlain, ("%who%", who));
    }

    private static IEnumerator CoWrite(List<string> lines)
    {
        for (var waited = 0f; waited < 10f && MeetingHud.Instance == null; waited += Time.deltaTime) yield return null;

        var hud = HudManager.Instance;
        var local = PlayerControl.LocalPlayer;
        if (MeetingHud.Instance == null || hud == null || hud.Chat == null || local == null) yield break;

        foreach (var line in lines) hud.Chat.AddChat(local, line, false);
    }

    /// <summary>Portail d'arrivée (0 ou 1) pour ce joueur là où il se tient, ou nul s'il ne peut pas passer.</summary>
    public static int? DestinationFor(PlayerControl player) =>
        PortalRules.Destination(_active, player.CanMove, NearPortal(player));

    /// <summary>Vrai si le Faiseur peut rejoindre ce portail (0 ou 1) de là où il se tient.</summary>
    public static bool MakerCanReach(PlayerControl maker, int target) =>
        target < Portals.Count && PortalRules.MakerCanReach(target, _active, maker.CanMove, NearPortal(maker), Options.FromAnywhere);

    /// <summary>Texte du bouton du Faiseur vers ce portail (0 ou 1) : la salle où il se trouve.</summary>
    public static string LabelOf(int index)
    {
        if (_labels == null)
        {
            var first = PlaceName(0);
            var second = PlaceName(1);
            _labels = new[] { PortalRules.Label(first, second, 0), PortalRules.Label(second, first, 1) };
        }

        return _labels[index];
    }

    private static string PlaceName(int index)
    {
        try
        {
            var place = index < Portals.Count ? RoomOf(Portals[index].Position) : null;
            if (place is { } found && TranslationController.Instance != null)
            {
                var room = TranslationController.Instance.GetString((SystemTypes)found.Room);
                return found.Nearby ? Texts.Format(TextKeys.PortalNearRoom, ("%room%", room)) : room;
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Faiseur de portails : salle du portail {index + 1} non trouvée : {exception.Message}");
        }

        // Carte sans salle connue : les deux boutons seront numérotés.
        return Texts.Get(TextKeys.PortalPlace);
    }

    /// <summary>Salle où se trouve ce point, ou la plus proche ; sert aussi au journal de partie.</summary>
    internal static (int Room, bool Nearby)? RoomOf(Vector2 position)
    {
        var ship = ShipStatus.Instance;
        if (ship == null || ship.AllRooms == null) return null;

        var spots = new List<RoomSpot>();
        foreach (var room in ship.AllRooms)
        {
            var area = room != null ? room.roomArea : null;
            // Une zone éteinte répond toujours « distance nulle » : elle fausserait le choix.
            if (room == null || area == null || !area.isActiveAndEnabled) continue;

            var size = area.bounds.size;
            spots.Add(new RoomSpot(
                (int)room.RoomId,
                area.OverlapPoint(position),
                Vector2.Distance(position, area.ClosestPoint(position)),
                size.x * size.y,
                room.RoomId is SystemTypes.Outside or SystemTypes.Hallway));
        }

        return PortalRules.RoomOf(spots);
    }

    // Portail à portée de ce joueur (0 ou 1), ou nul.
    private static int? NearPortal(PlayerControl player)
    {
        int? near = null;
        var best = PortalRules.Reach;
        Vector2 position = player.GetTruePosition();
        for (var index = 0; index < Portals.Count; index++)
        {
            var distance = Vector2.Distance(position, Portals[index].Position);
            if (distance > best) continue;

            near = index;
            best = distance;
        }

        return near;
    }

    /// <summary>
    /// Le joueur local entre dans un portail. Il attend d'abord le temps réglé, sans pouvoir
    /// bouger et toujours exposé (meurtre, arrosage du Pyromane…) ; puis il est déplacé chez
    /// tous par le jeu et le passage est annoncé. Une réunion ou sa mort annulent le passage.
    /// </summary>
    /// <param name="destination">Portail d'arrivée (0 ou 1), déjà vérifié par le bouton.</param>
    public static void Travel(PlayerControl local, int destination)
    {
        if (local.NetTransform == null || _travelling) return;

        var delay = Options.TravelDelay;
        if (PortalRules.TravelsAtOnce(delay))
        {
            Arrive(local, destination);
            return;
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Faiseur de portails : le joueur local entre dans un portail ; il attend {delay:0.#} s sans bouger (réglage), toujours exposé, avant d'arriver au portail {destination + 1} (« {LabelOf(destination)} »).");
        // Chez tous : l'animation du scanner sur lui pendant l'attente (un fantôme n'en a pas).
        if (local.Data != null && !local.Data.IsDead) local.RpcPortalEnter(delay);
        Coroutines.Start(CoTravel(delay, destination));
    }

    private static IEnumerator CoTravel(float seconds, int destination)
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null || local.Data == null) yield break;

        _travelling = true;
        var aliveAtStart = !local.Data.IsDead;
        var until = Time.time + seconds;
        _travelUntil = until;
        _travelSeconds = seconds;
        var completed = true;
        if (local.NetTransform != null) local.NetTransform.Halt();
        while (Time.time < until)
        {
            if (local == null || local.Data == null
                || !PortalRules.TravelContinues(aliveAtStart, !local.Data.IsDead, MeetingHud.Instance != null))
            {
                completed = false;
                break;
            }

            local.moveable = false;
            yield return null;
        }

        _travelling = false;
        if (local == null) yield break;

        local.moveable = true;
        if (!completed)
        {
            ProjetMogusPlugin.Logger.LogInfo("Faiseur de portails : passage annulé pendant l'attente (réunion, ou le joueur a été tué).");
            yield break;
        }

        Arrive(local, destination);
    }

    private static void Arrive(PlayerControl local, int destination)
    {
        if (destination < 0 || destination >= Portals.Count || local.NetTransform == null) return;

        var target = Portals[destination].Position;
        // Le point noté est celui des pieds du Faiseur à la pose : on remonte au centre du joueur.
        Vector2 offset = (Vector2)local.transform.position - local.GetTruePosition();
        local.NetTransform.RpcSnapTo(target + offset);
        local.RpcPortalUse((byte)destination);
        _useCooldown = Options.UseCooldown;
    }

    // Avant l'activation, seuls le Faiseur et les fantômes voient les portails, à moitié ; ensuite, tous.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate(HudManager __instance)
    {
        // Hors partie (salon, écran de fin) : tout est oublié tout de suite, même après un abandon.
        if (ShipStatus.Instance == null)
        {
            if (Portals.Count > 0 || _active || _refreshHud || Scanning.Count > 0 || Journal.Count > 0 || _useCooldown > 0f) Forget();
            return;
        }

        if (_failed) return;

        try
        {
            _useCooldown = PortalRules.CooldownAfter(_useCooldown, Time.deltaTime, MeetingHud.Instance != null || ExileController.Instance != null);
            var local = PlayerControl.LocalPlayer;
            var viewer = local != null ? local.Data : null;
            var opacity = PortalRules.Opacity(viewer != null && PortalMakerRole.Is(viewer), viewer != null && viewer.IsDead, _active);
            for (var index = 0; index < Portals.Count; index++)
            {
                var (position, portal, renderer) = Portals[index];
                if (portal == null)
                {
                    portal = new GameObject("ProjetMogusPortal");
                    renderer = portal.AddComponent<SpriteRenderer>();
                    renderer.sprite = PortalPad.Image;
                    // À plat sous les pieds : derrière les joueurs qui marchent dessus.
                    portal.transform.position = new Vector3(position.x, position.y, (position.y / 1000f) + 0.01f);
                    Portals[index] = (position, portal, renderer);
                }

                if (renderer != null && Mathf.Abs(renderer.color.a - opacity) > 0.001f) renderer.color = new Color(1f, 1f, 1f, opacity);
            }

            // Une fois après la seconde pose (« Portail » disparaît), une fois après l'activation
            // (les deux destinations apparaissent chez le Faiseur).
            if (_refreshHud && local != null && local.Data != null && local.Data.Role != null && MeetingHud.Instance == null && local.CanMove)
            {
                _refreshHud = false;
                __instance.SetHudActive(local, local.Data.Role, true);
            }
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Faiseur de portails : affichage abandonné pour cette partie : {exception}");
        }
    }

    private static string NameOf(byte playerId)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Fin de réunion : la paire posée devient utilisable par tous.
        [RegisterEvent]
        public static void OnEndMeeting(EndMeetingEvent e)
        {
            // Comme les boutons de rôle de MiraAPI : le délai repart en entier après une réunion.
            _useCooldown = Options.UseCooldown;
            if (_active || !PortalRules.ActivatesAtMeetingEnd(Portals.Count)) return;

            _active = true;
            _refreshHud = true;
            ProjetMogusPlugin.Logger.LogInfo("Faiseur de portails : fin de réunion, les deux portails sont actifs ; " +
                $"près d'un portail, « Utiliser » devient « Entrer » ; le Faiseur a ses deux boutons « {LabelOf(0)} » et « {LabelOf(1)} ».");
        }

        // Réunion : chez le Faiseur vivant, le journal des passages part dans sa discussion.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            try
            {
                var local = PlayerControl.LocalPlayer;
                var tellsLocal = local != null && local.Data != null && !local.Data.IsDead && PortalMakerRole.Is(local.Data);
                if (tellsLocal && Journal.Count > 0)
                {
                    var lines = new List<string>();
                    foreach (var (player, time) in Journal) lines.Add(Describe(player, Time.time - time));
                    ProjetMogus.Journal.JournalFacts.Report(ProjetMogus.Journal.FactKind.PortalLog, null, (byte)System.Math.Min(lines.Count, byte.MaxValue));
                    ProjetMogusPlugin.Logger.LogInfo(
                        $"Faiseur de portails : {lines.Count} passage(s) écrit(s) dans sa discussion (pseudo caché : {Options.LogOnlyColor}, heure : {Options.LogTime}).");
                    Coroutines.Start(CoWrite(lines));
                }

                Journal.Clear();
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Faiseur de portails : journal non écrit : {exception}");
            }
        }
    }
}
