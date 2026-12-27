using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.Events;
using MiraAPI.Events.Vanilla.Gameplay;
using MiraAPI.Events.Vanilla.Meeting;
using MiraAPI.GameOptions;
using Reactor.Networking.Attributes;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Undertaker;

/// <summary>
/// Le cadavre traîné par le Croque-mort, chez tous les joueurs. La saisie et le lâcher sont
/// annoncés à tous (messages Reactor). Entre les deux, chaque joueur déplace le cadavre à chaque
/// image d'après la position qu'il voit du Croque-mort : derrière lui, à l'opposé de son dernier
/// déplacement, ou sur lui si un mur est entre les deux. Une réunion, la mort, la déconnexion
/// ou le changement de rôle du Croque-mort, ou la disparition du cadavre (mangé par le Vautour)
/// mettent fin au transport chez chacun, sans message : le cadavre reste où il est.
/// Évents : chacun voit le Croque-mort entrer dans un évent et en sortir (le jeu l'annonce à
/// tous, <c>PlayerControl.inVent</c>). Tant qu'il y est, chaque joueur cache le cadavre (images
/// et zones de contact éteintes : ni vu, ni signalé, ni mangé) et le garde sur lui, donc à l'évent
/// où il se trouve ; il réapparaît à sa sortie, ou là où il est si le transport s'arrête.
/// Chez le Croque-mort seul : vitesse multipliée, bouton de meurtre bloqué, évents bloqués si le
/// réglage les interdit. Les décisions suivent <see cref="UndertakerRules"/>.
/// </summary>
[HarmonyPatch]
public static class UndertakerState
{
    // Chez tous : qui traîne quel cadavre (identifiant du joueur mort), et le cadavre lui-même.
    private static byte? _dragger;
    private static byte? _bodyOwner;
    private static DeadBody? _body;

    // Chez tous : position du Croque-mort à l'image précédente, direction de son dernier pas.
    private static Vector2 _lastPosition;
    private static (float X, float Y)? _direction;

    // Chez le Croque-mort seul : vitesse d'origine et vitesse posée pendant le transport.
    private static bool _speedApplied;
    private static float _speedBefore;
    private static float _speedSet;

    // Chez tous : cadavre caché pendant que le Croque-mort est dans un évent, et ce qui a été
    // éteint pour le cacher (rallumé tel quel à la sortie).
    private static bool _hidden;
    private static readonly List<Renderer> HiddenRenderers = new();
    private static readonly List<Collider2D> HiddenColliders = new();

    private static bool _failed;
    private static bool _killBlockFailed;
    private static bool _ventBlockFailed;
    private static bool _killBlockLogged;
    private static bool _ventBlockLogged;

    private static UndertakerOptions Options => OptionGroupSingleton<UndertakerOptions>.Instance;

    /// <summary>Vrai si ce joueur traîne un cadavre en ce moment.</summary>
    public static bool IsDragging(byte playerId) => _dragger.HasValue && _dragger.Value == playerId;

    /// <summary>Position (celle du jeu pour un signalement) du cadavre traîné, telle que la voit ce joueur ; nulle s'il n'y en a pas.</summary>
    public static Vector2? DraggedBodyPosition() => _dragger.HasValue && _body != null ? _body.TruePosition : null;

    /// <summary>
    /// Vrai si ce cadavre est caché dans un évent avec le Croque-mort : les rôles qui visent un
    /// cadavre (Vautour) doivent l'ignorer.
    /// </summary>
    public static bool IsHidden(DeadBody? body) => _hidden && body != null && _body != null && body == _body;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        RestoreSpeed(PlayerControl.LocalPlayer, "nouvelle partie");
        Forget();
        Corpses.Forget();
        _failed = false;
        _killBlockFailed = false;
        _ventBlockFailed = false;
        _killBlockLogged = false;
        _ventBlockLogged = false;
    }

    /// <summary>Corps le plus proche de ce joueur dans ce rayon, sans mur entre eux, ou nul.</summary>
    public static DeadBody? NearestBody(PlayerControl? from, float radius)
    {
        if (from == null) return null;

        DeadBody? best = null;
        var bestDistance = radius;
        Vector2 origin = from.GetTruePosition();
        foreach (var body in Corpses.Current())
        {
            if (body == null || IsHidden(body)) continue;

            var distance = Vector2.Distance(origin, body.TruePosition);
            if (distance > bestDistance) continue;

            // Même contrôle que le jeu pour signaler un corps, fait seulement pour un corps assez proche.
            var wall = PhysicsHelpers.AnythingBetween(origin, body.TruePosition, Constants.ShipAndObjectsMask, false);
            if (!UndertakerRules.InReach(distance, radius, wall)) continue;

            best = body;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>Le Croque-mort saisit le cadavre de ce joueur, chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.UndertakerDrag)]
    public static void RpcUndertakerDrag(this PlayerControl undertaker, byte bodyOwnerId)
    {
        try
        {
            DeadBody? found = null;
            foreach (var body in Object.FindObjectsOfType<DeadBody>())
            {
                if (body != null && body.ParentId == bodyOwnerId)
                {
                    found = body;
                    break;
                }
            }

            var alive = undertaker.Data != null && !undertaker.Data.IsDead && !undertaker.Data.Disconnected;
            if (!UndertakerRules.AcceptsDrag(UndertakerRole.Is(undertaker.Data), alive, MeetingHud.Instance != null, _dragger.HasValue, found != null))
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Croque-mort : saisie du cadavre de {NameOf(bodyOwnerId)} par {NameOf(undertaker.PlayerId)} refusée " +
                    $"(pas le Croque-mort vivant, réunion en cours, un cadavre déjà traîné{(_dragger.HasValue ? $" par {NameOf(_dragger.Value)}" : string.Empty)}, " +
                    $"ou cadavre introuvable ici : {(found != null ? "trouvé" : "introuvable")}).");
                return;
            }

            _dragger = undertaker.PlayerId;
            _bodyOwner = bodyOwnerId;
            ProjetMogus.Journal.GameJournal.Action("body_dragged", undertaker, bodyOwnerId);
            _body = found;
            _lastPosition = undertaker.GetTruePosition();
            _direction = null;
            _killBlockLogged = false;
            _ventBlockLogged = false;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Croque-mort : {NameOf(undertaker.PlayerId)} saisit le cadavre de {NameOf(bodyOwnerId)} en ({found!.TruePosition.x:0.0} ; {found.TruePosition.y:0.0}) ; " +
                $"le cadavre le suivra à {UndertakerRules.BehindDistance:0.0#} derrière lui dès qu'il bougera. Pendant le transport : pas de meurtre, " +
                (Options.VentWhileDragging ? "évents permis avec le cadavre" : "pas d'évent (réglage)") + $", vitesse à {Options.DragSpeed:0} %.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : saisie non appliquée : {exception}");
        }
    }

    /// <summary>Le Croque-mort lâche le cadavre à cet endroit (celui où il le voit), chez tous les joueurs.</summary>
    [MethodRpc((uint)ModRpc.UndertakerDrop)]
    public static void RpcUndertakerDrop(this PlayerControl undertaker, Vector2 position)
    {
        try
        {
            if (!UndertakerRules.AcceptsDrop(IsDragging(undertaker.PlayerId)))
            {
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Croque-mort : lâcher de {NameOf(undertaker.PlayerId)} ignoré ici : il ne traîne rien chez ce joueur (transport déjà fini par une réunion, une mort ou la disparition du cadavre).");
                return;
            }

            ProjetMogus.Journal.GameJournal.Action("body_dropped", undertaker, _bodyOwner, ("x", position.x), ("y", position.y));

            var owner = _bodyOwner;
            if (_body != null)
            {
                PlaceBody(_body, position);
                ProjetMogusPlugin.Logger.LogInfo(
                    $"Croque-mort : {NameOf(undertaker.PlayerId)} lâche le cadavre de {NameOf(owner)} en ({position.x:0.0} ; {position.y:0.0}), même endroit chez tous.");
            }
            else
            {
                ProjetMogusPlugin.Logger.LogInfo($"Croque-mort : {NameOf(undertaker.PlayerId)} lâche le cadavre de {NameOf(owner)}, qui n'existe plus chez ce joueur.");
            }

            Forget();
            RestoreSpeed(PlayerControl.LocalPlayer, "cadavre lâché");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : lâcher non appliqué : {exception}");
        }
    }

    // Chaque image, chez chaque joueur : le cadavre suit le Croque-mort ; chez lui, vitesse ajustée.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Partie finie (salon, écran de fin) : rien ne doit rester, surtout pas la vitesse modifiée
        // dans le lobby. Avant le test d'abandon : une saisie reçue après une erreur serait sinon
        // gardée jusqu'à la carte suivante.
        if (ShipStatus.Instance == null)
        {
            try
            {
                RestoreSpeed(PlayerControl.LocalPlayer, "fin de partie");
                if (_dragger.HasValue) Forget();
            }
            catch (Exception exception)
            {
                // Pas répété : la vitesse et le transport sont notés rendus avant d'être touchés.
                ProjetMogusPlugin.Logger.LogError($"Croque-mort : état de la partie finie mal oublié : {exception}");
            }

            return;
        }

        if (_failed) return;

        try
        {
            var local = PlayerControl.LocalPlayer;
            if (_dragger.HasValue) Follow();
            UpdateLocalSpeed(local);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : transport du cadavre abandonné pour cette partie : {exception}");
            try
            {
                // Sans cela, le Croque-mort resterait « en train de traîner » toute la partie
                // (meurtre bloqué, bouton Lâcher) et le cadavre pourrait rester caché.
                Forget();
                RestoreSpeed(PlayerControl.LocalPlayer, "erreur");
            }
            catch (Exception inner)
            {
                ProjetMogusPlugin.Logger.LogError($"Croque-mort : vitesse non remise après l'erreur : {inner}");
            }
        }
    }

    private static void Follow()
    {
        var dragger = PlayerById(_dragger!.Value);
        var info = dragger != null ? dragger.Data : null;
        var stillThere = UndertakerRules.DragContinues(
            draggerIsUndertaker: UndertakerRole.Is(info),
            draggerAlive: info != null && !info.IsDead,
            draggerConnected: dragger != null && info != null && !info.Disconnected,
            bodyExists: _body != null,
            inMeeting: MeetingHud.Instance != null);
        if (!stillThere)
        {
            var why = dragger == null || info == null || info.Disconnected ? "le Croque-mort a quitté la partie"
                : info.IsDead ? "le Croque-mort est mort"
                : !UndertakerRole.Is(info) ? "il n'est plus Croque-mort"
                : _body == null ? "le cadavre a disparu (mangé par le Vautour ?)"
                : "une réunion est en cours";
            Stop(why);
            return;
        }

        Vector2 position = dragger!.GetTruePosition();
        var inVent = dragger.inVent;
        var step = position - _lastPosition;
        _lastPosition = position;
        _direction = UndertakerRules.StepDirection(_direction, step.x, step.y, inVent);

        // Évent : le cadavre disparaît avec lui, et réapparaît à sa sortie.
        var hide = UndertakerRules.HidesBody(true, inVent);
        if (hide && !_hidden) HideBody(_body!);
        else if (!hide && _hidden) ShowBody("il sort de l'évent");

        var spot = UndertakerRules.BodySpot(position.x, position.y, _direction, inVent);
        if (!spot.HasValue) return;

        if (inVent)
        {
            // Caché, sur lui : il suit ses passages d'évent en évent.
            PlaceBody(_body!, position);
            return;
        }

        var wanted = new Vector2(spot.Value.X, spot.Value.Y);
        var wall = PhysicsHelpers.AnythingBetween(position, wanted, Constants.ShipAndObjectsMask, false);
        var settled = UndertakerRules.Settle(spot.Value, position.x, position.y, wall);
        PlaceBody(_body!, new Vector2(settled.X, settled.Y));
    }

    // Cadavre caché : images éteintes (le corps, son sang) et zones de contact éteintes, ce qui
    // empêche de le signaler ou de cliquer dessus. Seul ce qui était allumé est éteint, pour être
    // rallumé tel quel.
    private static void HideBody(DeadBody body)
    {
        _hidden = true;
        foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null || !renderer.enabled) continue;

            renderer.enabled = false;
            HiddenRenderers.Add(renderer);
        }

        foreach (var collider in body.GetComponentsInChildren<Collider2D>(true))
        {
            if (collider == null || !collider.enabled) continue;

            collider.enabled = false;
            HiddenColliders.Add(collider);
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Croque-mort : {NameOf(_dragger)} entre dans un évent avec le cadavre de {NameOf(_bodyOwner)} ; le cadavre est caché ici " +
            $"({HiddenRenderers.Count} image(s), {HiddenColliders.Count} zone(s) de contact éteintes : ni vu, ni signalé, ni mangé) et voyage avec lui.");
    }

    // Rallume ce que HideBody a éteint ; sans effet si rien n'est caché.
    private static void ShowBody(string why)
    {
        if (!_hidden) return;

        _hidden = false;
        foreach (var renderer in HiddenRenderers)
        {
            if (renderer != null) renderer.enabled = true;
        }

        foreach (var collider in HiddenColliders)
        {
            if (collider != null) collider.enabled = true;
        }

        HiddenRenderers.Clear();
        HiddenColliders.Clear();
        ProjetMogusPlugin.Logger.LogInfo(
            $"Croque-mort : le cadavre caché dans l'évent réapparaît ({why})" +
            (_body != null ? $" en ({_body.TruePosition.x:0.0} ; {_body.TruePosition.y:0.0})." : "."));
    }

    // Pose le cadavre pour que sa position « de signalement » soit celle voulue.
    private static void PlaceBody(DeadBody body, Vector2 truePosition)
    {
        var transform = body.transform;
        Vector3 current = transform.position;
        var offset = new Vector2(current.x, current.y) - body.TruePosition;
        var x = truePosition.x + offset.x;
        var y = truePosition.y + offset.y;
        // Même profondeur que le jeu donne aux corps : d'après la hauteur.
        transform.position = new Vector3(x, y, y / 1000f);
    }

    private static void Stop(string why)
    {
        ProjetMogusPlugin.Logger.LogInfo(
            $"Croque-mort : fin du transport du cadavre de {NameOf(_bodyOwner)} par {NameOf(_dragger)} ({why}) ; " +
            (_body != null ? $"le cadavre reste en ({_body.TruePosition.x:0.0} ; {_body.TruePosition.y:0.0})." : "plus de cadavre à poser."));
        Forget();
    }

    // Fin du transport : un cadavre caché dans un évent réapparaît là où il est (l'évent du Croque-mort).
    private static void Forget()
    {
        try
        {
            ShowBody("fin du transport");
        }
        catch (Exception exception)
        {
            HiddenRenderers.Clear();
            HiddenColliders.Clear();
            _hidden = false;
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : cadavre caché non rallumé : {exception}");
        }

        _dragger = null;
        _bodyOwner = null;
        _body = null;
        _direction = null;
    }

    // Chez le Croque-mort qui traîne : vitesse multipliée ; remise dès qu'il ne traîne plus.
    private static void UpdateLocalSpeed(PlayerControl? local)
    {
        if (local == null || local.Data == null) return;

        var wanted = IsDragging(local.PlayerId) && !local.Data.IsDead;
        if (!wanted)
        {
            RestoreSpeed(local, "transport fini");
            return;
        }

        if (_speedApplied) return;

        var physics = local.MyPhysics;
        if (physics == null) return;

        var factor = UndertakerRules.SpeedFactor(Options.DragSpeed);
        _speedBefore = physics.Speed;
        _speedSet = _speedBefore * factor;
        _speedApplied = true;
        physics.Speed = _speedSet;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Croque-mort : vitesse pendant le transport {_speedBefore:0.00} -> {_speedSet:0.00} (réglage {Options.DragSpeed:0} %), chez lui seul.");
    }

    private static void RestoreSpeed(PlayerControl? local, string why)
    {
        if (!_speedApplied) return;

        _speedApplied = false;
        var physics = local != null ? local.MyPhysics : null;
        if (physics == null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Croque-mort : vitesse d'origine non remise ({why}) : joueur local introuvable.");
            return;
        }

        if (Mathf.Abs(physics.Speed - _speedSet) > 0.0001f)
        {
            // Quelqu'un d'autre a changé la vitesse entre-temps : on ne l'écrase pas.
            ProjetMogusPlugin.Logger.LogWarning(
                $"Croque-mort : vitesse non remise ({why}) : elle vaut {physics.Speed:0.00} au lieu des {_speedSet:0.00} posés, quelque chose d'autre l'a changée.");
            return;
        }

        physics.Speed = _speedBefore;
        ProjetMogusPlugin.Logger.LogInfo($"Croque-mort : vitesse remise à {_speedBefore:0.00} ({why}).");
    }

    // ---- Blocages pendant le transport, chez le Croque-mort -----------------------------------

    private static bool LocalDragging()
    {
        var local = PlayerControl.LocalPlayer;
        return local != null && IsDragging(local.PlayerId);
    }

    // Le jeu choisit la cible du bouton de meurtre à chaque image : pendant le transport, il n'y en a pas.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(KillButton), nameof(KillButton.SetTarget))]
    public static void AfterKillTarget(KillButton __instance)
    {
        if (_killBlockFailed) return;

        try
        {
            if (__instance.currentTarget == null || !UndertakerRules.BlocksKill(LocalDragging())) return;

            // Rappel avec une cible nulle : le jeu efface lui-même le contour et grise le bouton.
            __instance.SetTarget(null);
            if (_killBlockLogged) return;

            _killBlockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo("Croque-mort : bouton de meurtre grisé, il traîne un cadavre.");
        }
        catch (Exception exception)
        {
            // Une seule ligne : ce patch passe à chaque image.
            _killBlockFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : bouton de meurtre non bloqué pendant le transport, abandonné pour cette partie : {exception}");
        }
    }

    // Ceinture et bretelles : un cadavre caché n'a plus de zone de contact, donc ni le bouton
    // Signaler ni un clic ne le trouvent ; si quelque chose appelait quand même son OnClick
    // (le signalement du jeu), il est refusé.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(DeadBody), nameof(DeadBody.OnClick))]
    public static bool BeforeBodyClick(DeadBody __instance)
    {
        try
        {
            if (!IsHidden(__instance)) return true;

            ProjetMogusPlugin.Logger.LogInfo($"Croque-mort : signalement du cadavre de {NameOf(_bodyOwner)} refusé, il est caché dans un évent avec le Croque-mort.");
            return false;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : clic sur un cadavre non contrôlé : {exception}");
            return true;
        }
    }

    // Évents interdits au Croque-mort qui traîne, si le réglage ne les permet pas (permis par
    // défaut). En tout dernier : le postfix de MiraAPI sur Vent.CanUse (VentCanUsePatch) réécrit
    // canUse et couldUse en entier, il effacerait un blocage posé avant lui.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(Vent), nameof(Vent.CanUse))]
    public static void AfterVentCanUse(NetworkedPlayerInfo pc, ref bool canUse, ref bool couldUse, ref float __result)
    {
        if (_ventBlockFailed) return;

        try
        {
            if (pc == null || !_dragger.HasValue || !canUse && !couldUse) return;
            if (!UndertakerRules.BlocksVent(IsDragging(pc.PlayerId), Options.VentWhileDragging)) return;

            canUse = false;
            couldUse = false;
            __result = float.MaxValue;
            if (_ventBlockLogged) return;

            _ventBlockLogged = true;
            ProjetMogusPlugin.Logger.LogInfo($"Croque-mort : évents interdits à {pc.PlayerName} tant qu'il traîne un cadavre (réglage « peut emprunter les évents en traînant » coupé).");
        }
        catch (Exception exception)
        {
            // Une seule ligne : ce patch passe en continu près d'un évent.
            _ventBlockFailed = true;
            ProjetMogusPlugin.Logger.LogError($"Croque-mort : évents non interdits pendant le transport, abandonné pour cette partie : {exception}");
        }
    }

    private static PlayerControl? PlayerById(byte id)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return info != null ? info.Object : null;
    }

    private static string NameOf(byte? playerId)
    {
        if (!playerId.HasValue) return "?";

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId.Value) : null;
        return info != null ? info.PlayerName : $"joueur {playerId.Value}";
    }

    /// <summary>
    /// Évènements de MiraAPI. Dans une classe à part, sans patch : depuis MiraAPI 0.6.2, une classe
    /// qui porte un attribut Harmony n'est plus lue pour les évènements (ils ne seraient plus appelés).
    /// </summary>
    [RegisterEventContainer]
    public static class Events
    {
        // Réunion : le transport s'arrête chez chacun, le cadavre reste où il est.
        [RegisterEvent]
        public static void OnStartMeeting(StartMeetingEvent e)
        {
            try
            {
                if (!_dragger.HasValue) return;

                Stop("une réunion commence");
                RestoreSpeed(PlayerControl.LocalPlayer, "réunion");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Croque-mort : transport non arrêté à la réunion : {exception}");
            }
        }

        // Ceinture et bretelles : sans cible, le bouton de meurtre ne tue déjà plus (MiraAPI tue la
        // cible du bouton). Si un meurtre partait quand même, MiraAPI l'annonce avant de le faire,
        // chez tous les joueurs, et c'est l'hôte qui tranche : comme chacun sait qui traîne un corps,
        // chacun l'annule, l'hôte compris.
        [RegisterEvent]
        public static void OnBeforeMurder(BeforeMurderEvent e)
        {
            try
            {
                var killer = e.Source;
                if (killer == null || !UndertakerRules.BlocksKill(IsDragging(killer.PlayerId))) return;

                e.Cancel();
                ProjetMogusPlugin.Logger.LogInfo($"Croque-mort : meurtre de {NameOf(killer.PlayerId)} annulé, il traîne un cadavre.");
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Croque-mort : meurtre non contrôlé : {exception}");
            }
        }
    }
}
