using System;
using System.Collections.Generic;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Roles;
using ProjetMogus.Features.Maps.Settings;
using ProjetMogus.Features.Roles;
using ProjetMogus.Journal;
using Reactor.Networking.Attributes;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Jumelles du poste de guet de The Fungle, affaiblies (décisions de l'utilisateur du 4 décembre
/// 2026), derrière les réglages de carte de The Fungle :
/// un seul joueur à la fois, éjection de l'occupant après un décompte quand un autre les réclame
/// (délai pour le seul éjecté), vue commune à tous, reflet pour les joueurs dans la zone vue.
/// </summary>
/// <remarks>
/// Ce que fait le jeu (lu dans les bibliothèques, appels relevés par MethodXrefScanCache) :
/// la console des jumelles est une <c>SystemConsole</c> dont le mini-jeu est un
/// <c>FungleSurveillanceMinigame</c>. <c>SystemConsole.Use</c> arrête le joueur, crée le mini-jeu
/// sous la caméra principale et appelle <c>Begin</c>, qui place la caméra des jumelles
/// (<c>FungleSecurityCamera</c>) d'après <c>FungleShipStatus.LastBinocularPos</c> (position
/// locale) ; <c>Close</c> y range sa position. Rien n'est envoyé aux autres joueurs : plusieurs
/// joueurs peuvent regarder en même temps, chacun avec sa propre vue. Le mod ajoute donc ses
/// propres messages (Reactor, numéros 210 à 219) ; l'hôte arbitre (<see cref="BinocularArbiter"/>).
/// Positions échangées en coordonnées du monde (centre de la vue), pas en position locale.
/// La caméra est attachée à la fenêtre, qui monte de 8 en s'ouvrant, collisions coupées : toute
/// position lue ou posée pendant l'ouverture tient compte de ce qu'il reste à parcourir
/// (<see cref="RemainingSlide"/>). La limite de la vue est la ligne « SecurityBoundary » de la carte.
/// Les morts regardent librement, comme dans le jeu d'origine : ils ne prennent pas les jumelles,
/// ne déplacent pas la vue commune et ne déclenchent pas de reflet.
/// Une fenêtre fermée par une réunion est détruite sans passer par Close : on le repère aussi
/// à chaque image.
/// </remarks>
[HarmonyPatch]
public static partial class FungleBinoculars
{
    /// <summary>Arbitre des jumelles, chez l'hôte seul.</summary>
    internal static readonly BinocularArbiter Arbiter = new();

    // Chez chaque joueur : qui regarde et où (pour le reflet), dernière position de la vue.
    private static readonly Dictionary<byte, BinocularView> Viewers = new();
    private static Vector2? _shared;
    private static (float HalfWidth, float HalfHeight)? _knownHalf;
    private static byte _occupantKnown = BinocularArbiter.Nobody;

    // Décompte d'éjection annoncé par l'hôte (pour les messages à l'écran).
    private static byte _waitRequester = BinocularArbiter.Nobody;
    private static byte _waitOccupant = BinocularArbiter.Nobody;
    private static float _waitEnd;

    // Joueur local.
    private static SystemConsole? _pendingConsole;
    private static bool _openingGranted;
    private static FungleSurveillanceMinigame? _localMinigame;
    private static bool _localViewing;
    private static Vector2 _localLastPos;
    private static Vector2 _lastSentPos;
    private static float _lastSentTime;
    private static bool _startLogged;

    // Position attendue à la fin de l'ouverture, vérifiée une fois la fenêtre en place.
    private static Vector2? _openingTarget;
    private static bool _openingShared;

    // Limite de la vue sur la carte, lue une fois par partie (vide = introuvable).
    private static readonly List<(float X, float Y)> Boundary = new();
    private static bool _boundarySearched;

    // Consoles des jumelles de la carte, cherchées une fois par partie.
    private static readonly List<SystemConsole> Consoles = new();
    private static bool _consolesSearched;

    private static float _nextHostTick;
    private static bool _failed;

    private static FungleSettings Settings => OptionGroupSingleton<FungleSettings>.Instance;

    /// <summary>Vrai si la partie se joue sur The Fungle.</summary>
    public static bool OnFungle => ShipStatus.Instance != null && ShipStatus.Instance.TryCast<FungleShipStatus>() != null;

    /// <summary>Vrai si au moins un des réglages des jumelles change quelque chose.</summary>
    private static bool AnyFeature(FungleSettings s) =>
        s.BinocularsOneAtATime || s.BinocularsSharedView || s.BinocularsGlint != GlintAudience.Nobody;

    private static bool Active => OnFungle && AnyFeature(Settings);

    private static bool OneAtATime => OnFungle && Settings.BinocularsOneAtATime;

    private static bool AmHost => AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;

    /// <summary>Dernière position connue de la vue des jumelles (monde), ou rien.</summary>
    public static Vector2? SharedPosition => _shared;

    // ---- Début de partie, réunion ----------------------------------------------------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Forget();
        _stateOfAGame = true;
        _failed = false;
        _onFungleGame = false;

        try
        {
            _onFungleGame = OnFungle;
            if (!_onFungleGame) return;

            var s = Settings;
            DecisionJournal.Record(
                $"Jumelles de The Fungle : un à la fois {YesNo(s.BinocularsOneAtATime)}, éjection après {s.BinocularsEjectDelay:0} s (0 = jamais), " +
                $"délai de l'éjecté {s.BinocularsEjectCooldown:0} s, vue commune {YesNo(s.BinocularsSharedView)}, reflet vu par {s.BinocularsGlint} après {s.BinocularsGlintDelay:0.0} s dans le cadran ; " +
                "vue des jumelles remise à la position de départ du jeu pour cette partie.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : réglages non lus en début de partie : {exception}");
        }
    }

    // Vrai entre le départ d'une carte et le premier passage hors partie : l'état est alors à oublier.
    private static bool _stateOfAGame;

    // La carte de la partie en cours est The Fungle : lu une fois au départ de la carte, pour le
    // suivi par image. Sur les autres cartes, ce suivi n'a rien à faire (état oublié au départ).
    private static bool _onFungleGame;

    // L'état des jumelles ne vit que le temps d'une partie, et s'oublie sans rien envoyer aux
    // autres joueurs. Gardé jusqu'au départ de la carte suivante, il servait encore pendant sa
    // première image : un joueur resté « aux jumelles » à la fin de la partie annonçait son départ
    // à tous avec l'ancienne position, sur n'importe quelle carte, et l'hôte arbitrait avec les
    // numéros de joueur de la partie d'avant (revue du 26 décembre 2026). Oublié dès le salon.
    private static void Forget()
    {
        Arbiter.Reset();
        Viewers.Clear();
        _shared = null;
        _knownHalf = null;
        _occupantKnown = BinocularArbiter.Nobody;
        ClearWait();
        _pendingConsole = null;
        _openingGranted = false;
        _localMinigame = null;
        _localViewing = false;
        _startLogged = false;
        _openingTarget = null;
        Boundary.Clear();
        _boundarySearched = false;
        Consoles.Clear();
        _consolesSearched = false;
        ResetDisplay();
        ResetButtonCooldown();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static void AfterMeetingStart()
    {
        try
        {
            if (!OnFungle) return;

            // L'hôte libère d'abord les jumelles : un départ reçu ensuite ne les passe à personne.
            if (AmHost && Settings.BinocularsOneAtATime)
            {
                var step = Arbiter.Meeting();
                if (step.Outcome != BinocularStepOutcome.Nothing)
                {
                    DecisionJournal.Record($"Jumelles : {step.Why} ({NameOf(step.Occupant)} les avait" +
                        (step.Requester != BinocularArbiter.Nobody ? $", {NameOf(step.Requester)} attendait" : string.Empty) + ").");
                    BroadcastFreed(step.Occupant, BinocularEndReason.Meeting);
                    if (step.Requester != BinocularArbiter.Nobody) PlayerControl.LocalPlayer.RpcBinocularCancel(step.Requester, step.Occupant, (byte)BinocularEndReason.Meeting);
                }
            }

            _occupantKnown = BinocularArbiter.Nobody;

            // La fenêtre est détruite par la réunion sans passer par Close : on la quitte ici,
            // en laissant la vue où elle est.
            if (_localViewing) LocalLeave(CurrentCameraPosition() ?? _localLastPos, "réunion");

            Viewers.Clear();
            ClearWait();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : réunion mal prise en compte : {exception}");
        }
    }

    // ---- Console : un à la fois ------------------------------------------------------------

    /// <summary>
    /// Clic sur les jumelles, un seul joueur à la fois : la demande part à l'hôte, la fenêtre ne
    /// s'ouvre qu'à sa réponse (ou tout de suite chez l'hôte).
    /// </summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(SystemConsole), nameof(SystemConsole.Use))]
    public static bool BeforeConsoleUse(SystemConsole __instance)
    {
        try
        {
            if (_openingGranted || !IsBinocularConsole(__instance) || !OneAtATime) return true;

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return true;

            // Un mort regarde sans demander : il ne prend les jumelles à personne.
            if (local.Data.IsDead) return true;

            // Même contrôle que le jeu : trop loin ou occupé ailleurs, il ne se passe rien.
            __instance.CanUse(local.Data, out var canUse, out _);
            if (!canUse) return true;

            _pendingConsole = __instance;
            if (_localViewing) return false;

            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : {NameOf(local.PlayerId)} demande les jumelles à l'hôte.");
            local.RpcBinocularRequest();
            return false;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : demande non envoyée, ouverture laissée au jeu : {exception}");
            return true;
        }
    }

    // ---- Fenêtre des jumelles --------------------------------------------------------------

    [HarmonyPostfix]
    [HarmonyPatch(typeof(FungleSurveillanceMinigame), nameof(FungleSurveillanceMinigame.Begin))]
    public static void AfterBegin(FungleSurveillanceMinigame __instance)
    {
        try
        {
            if (!Active) return;

            var local = PlayerControl.LocalPlayer;
            var camera = __instance.securityCamera;
            if (local == null || camera == null) return;

            var start = ViewCenter(__instance, camera);
            if (!_startLogged)
            {
                _startLogged = true;
                DecisionJournal.Record(
                    $"Jumelles : première ouverture de la partie : le jeu place la vue en ({start.x:0.00} ; {start.y:0.00}) " +
                    $"(position locale gardée par le jeu {Format(ShipStatus.Instance.TryCast<FungleShipStatus>()?.LastBinocularPos)}).");
            }

            var position = start;
            var useShared = Settings.BinocularsSharedView && _shared.HasValue;
            if (useShared && !FungleBinocularRules.InsideBoundary(ReadBoundary(), _shared!.Value.x, _shared.Value.y))
            {
                useShared = false;
                DecisionJournal.Record(
                    $"Jumelles : vue commune en ({_shared.Value.x:0.00} ; {_shared.Value.y:0.00}) ignorée, hors de la limite de la carte : placement du jeu gardé.");
            }

            if (useShared)
            {
                position = _shared!.Value;
                Place(__instance, camera, position);
            }

            if (local.Data != null && local.Data.IsDead)
            {
                DecisionJournal.Record(
                    $"Jumelles : {NameOf(local.PlayerId)}, mort, regarde librement à partir de ({position.x:0.00} ; {position.y:0.00}) : jumelles non prises, rien d'envoyé aux autres.");
                return;
            }

            if (useShared)
            {
                DecisionJournal.Record(
                    $"Jumelles : {NameOf(local.PlayerId)} les ouvre ; vue reprise en ({position.x:0.00} ; {position.y:0.00}), là où le précédent l'a laissée (vue commune).");
            }
            else
            {
                DecisionJournal.Record(
                    $"Jumelles : {NameOf(local.PlayerId)} les ouvre ; vue du jeu en ({position.x:0.00} ; {position.y:0.00})" +
                    (Settings.BinocularsSharedView ? " (pas de vue commune utilisable)." : " (vue commune coupée)."));
            }

            var half = HalfSizeOf(camera);
            _knownHalf = half;
            _localMinigame = __instance;
            _localViewing = true;
            _localLastPos = position;
            _lastSentPos = position;
            _lastSentTime = Time.time;
            _openingTarget = position;
            _openingShared = useShared;
            local.RpcBinocularOpened(position.x, position.y, half.HalfWidth, half.HalfHeight);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : ouverture mal suivie : {exception}");
        }
    }

    // Position de la vue envoyée régulièrement pendant qu'elle bouge (vue commune et reflet).
    [HarmonyPostfix]
    [HarmonyPatch(typeof(FungleSurveillanceMinigame), nameof(FungleSurveillanceMinigame.Update))]
    public static void AfterMinigameUpdate(FungleSurveillanceMinigame __instance)
    {
        if (!_localViewing || _localMinigame == null || __instance.Pointer != _localMinigame.Pointer) return;

        try
        {
            var camera = __instance.securityCamera;
            if (camera == null) return;

            if (!__instance.amOpening) CheckOpening(__instance, camera);

            var position = ViewCenter(__instance, camera);
            _localLastPos = position;
            if (!FungleBinocularRules.ShouldSendMove(Vector2.Distance(position, _lastSentPos), Time.time - _lastSentTime)) return;

            _lastSentPos = position;
            _lastSentTime = Time.time;
            var half = HalfSizeOf(camera);
            PlayerControl.LocalPlayer.RpcBinocularMove(position.x, position.y, half.HalfWidth, half.HalfHeight);
        }
        catch (Exception exception)
        {
            _localViewing = false;
            ProjetMogusPlugin.Logger.LogError($"Jumelles : position de la vue plus envoyée : {exception}");
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(FungleSurveillanceMinigame), nameof(FungleSurveillanceMinigame.Close), new Type[0])]
    public static void BeforeClose(FungleSurveillanceMinigame __instance)
    {
        try
        {
            if (!_localViewing || _localMinigame == null || __instance.Pointer != _localMinigame.Pointer) return;

            var camera = __instance.securityCamera;
            LocalLeave(camera != null ? ViewCenter(__instance, camera) : _localLastPos, "fermées par le joueur");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : fermeture mal suivie : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        // Hors partie (salon, écran de fin) : état oublié une fois, sans envoi, même après un abandon.
        if (ShipStatus.Instance == null)
        {
            if (!_stateOfAGame) return;

            _stateOfAGame = false;
            _onFungleGame = false;
            try
            {
                Forget();
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Jumelles : état de la partie finie mal oublié : {exception}");
            }

            return;
        }

        // Autre carte : ni jumelles ni message à suivre, à chaque image de toute la partie.
        if (_failed || !_onFungleGame) return;

        try
        {
            // Fenêtre détruite sans Close (réunion, mort...) : départ comme une fermeture.
            if (_localViewing && (_localMinigame == null || _localMinigame.WasCollected || !_localMinigame))
            {
                LocalLeave(_localLastPos, "fenêtre fermée par le jeu");
            }

            // L'heure d'abord : le reste lit le jeu.
            if (Time.time >= _nextHostTick && AmHost && Settings.BinocularsOneAtATime)
            {
                _nextHostTick = Time.time + 0.1f;
                HostTick();
            }

            UpdateDisplay();
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Jumelles : suivi abandonné pour cette partie : {exception}");
        }
    }

    private static void LocalLeave(Vector2 position, string why)
    {
        _localViewing = false;
        _localMinigame = null;
        _openingTarget = null;
        _localLastPos = position;
        var local = PlayerControl.LocalPlayer;
        if (local == null) return;

        DecisionJournal.Record($"Jumelles : {NameOf(local.PlayerId)} les quitte ({why}) ; vue laissée en ({position.x:0.00} ; {position.y:0.00}).");
        local.RpcBinocularRelease(position.x, position.y, true);
    }

    // ---- Arbitrage par l'hôte --------------------------------------------------------------

    /// <summary>Chez l'hôte : un joueur (ou un joueur de test) demande les jumelles.</summary>
    internal static void HostRequest(byte player)
    {
        if (!AmHost) return;

        // Mort entre sa demande et son arrivée : il regardera librement en recliquant.
        var status = StatusOf(player);
        if (status != BinocularPlayerStatus.Alive)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : demande de {NameOf(player)} ignorée ({(status == BinocularPlayerStatus.Dead ? "mort" : "parti")}).");
            return;
        }

        var host = PlayerControl.LocalPlayer;
        if (!OneAtATime)
        {
            // Demande d'un joueur dont les réglages diffèrent : on le laisse regarder.
            DecisionJournal.Record($"Jumelles : {NameOf(player)} demande les jumelles ; « un à la fois » est coupé : accordé.");
            BroadcastGrant(player);
            return;
        }

        var result = Arbiter.Request(player, Time.time, Settings.BinocularsEjectDelay);
        DecisionJournal.Record(
            $"Jumelles : {NameOf(player)} demande les jumelles" +
            (result.Occupant != BinocularArbiter.Nobody ? $" (occupées par {NameOf(result.Occupant)})" : string.Empty) +
            $" : {Describe(result.Outcome)} ({result.Why}).");

        switch (result.Outcome)
        {
            case BinocularRequestOutcome.Granted:
            case BinocularRequestOutcome.AlreadyOccupant:
                BroadcastGrant(player);
                break;
            case BinocularRequestOutcome.CountdownStarted:
            case BinocularRequestOutcome.AlreadyWaiting:
                host.RpcBinocularWait(player, Arbiter.Occupant, result.Seconds);
                break;
            default:
                host.RpcBinocularDenied(player, (byte)result.Outcome, result.Seconds);
                break;
        }
    }

    /// <summary>Chez l'hôte : un joueur quitte les jumelles de lui-même.</summary>
    internal static void HostRelease(byte player)
    {
        if (!AmHost || !OneAtATime) return;

        var waiting = Arbiter.Requester;
        var alive = waiting != BinocularArbiter.Nobody && StatusOf(waiting) == BinocularPlayerStatus.Alive;
        var near = alive && IsNear(waiting, out _);
        var release = Arbiter.Release(player, alive, near);
        if (!release.WasOccupant)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : départ de {NameOf(player)} sans effet sur l'arbitrage ({release.Why}).");
            return;
        }

        DecisionJournal.Record($"Jumelles : {NameOf(player)} les quitte : {release.Why}" +
            (waiting != BinocularArbiter.Nobody ? $" ({NameOf(waiting)})." : "."));
        if (release.HandedTo != BinocularArbiter.Nobody) BroadcastGrant(release.HandedTo);
        else if (release.CancelledRequester != BinocularArbiter.Nobody)
        {
            PlayerControl.LocalPlayer.RpcBinocularCancel(release.CancelledRequester, player, (byte)release.CancelReason);
        }
    }

    /// <summary>Chez l'hôte (outil de développement) : un joueur sans écran quitte les jumelles.</summary>
    internal static void HostReleaseOnBehalf(byte player)
    {
        if (!AmHost) return;

        BroadcastFreed(player, BinocularEndReason.OccupantLeft);
        HostRelease(player);
    }

    private static void HostTick()
    {
        if (Arbiter.Occupant == BinocularArbiter.Nobody) return;

        var requester = Arbiter.Requester;
        var requesterStatus = requester != BinocularArbiter.Nobody ? StatusOf(requester) : BinocularPlayerStatus.Gone;
        var near = false;
        var distance = -1f;
        if (requester != BinocularArbiter.Nobody && requesterStatus == BinocularPlayerStatus.Alive && Time.time >= Arbiter.CountdownEnd)
        {
            near = IsNear(requester, out distance);
        }

        var step = Arbiter.Step(Time.time, StatusOf(Arbiter.Occupant), requesterStatus, near, Settings.BinocularsEjectCooldown);
        var host = PlayerControl.LocalPlayer;
        switch (step.Outcome)
        {
            case BinocularStepOutcome.Ejected:
                DecisionJournal.Record(
                    $"Jumelles : {NameOf(step.Requester)} a attendu son tour (à {distance:0.00} de la console) : {NameOf(step.Occupant)} est éjecté ; {step.Why}.");
                host.RpcBinocularEject(step.Occupant, step.Requester, step.Cooldown);
                BroadcastGrant(step.Requester);
                break;
            case BinocularStepOutcome.Cancelled:
                DecisionJournal.Record(
                    $"Jumelles : attente de {NameOf(step.Requester)} annulée ({step.Why}" +
                    (step.Reason == BinocularEndReason.RequesterFar ? $", à {distance:0.00} de la console" : string.Empty) + $") ; {NameOf(step.Occupant)} garde les jumelles.");
                host.RpcBinocularCancel(step.Requester, step.Occupant, (byte)step.Reason);
                break;
            case BinocularStepOutcome.OccupantFreed:
                DecisionJournal.Record($"Jumelles : {NameOf(step.Occupant)} ne les a plus : {step.Why}.");
                BroadcastFreed(step.Occupant, step.Reason);
                if (step.Requester != BinocularArbiter.Nobody) host.RpcBinocularCancel(step.Requester, step.Occupant, (byte)step.Reason);
                break;
        }
    }

    private static void BroadcastGrant(byte player)
    {
        var position = _shared ?? EstimatedStart();
        var half = _knownHalf ?? EstimatedHalfSize();
        PlayerControl.LocalPlayer.RpcBinocularGrant(player, position.x, position.y, half.HalfWidth, half.HalfHeight);
    }

    private static void BroadcastFreed(byte player, BinocularEndReason reason)
    {
        var position = _shared ?? Vector2.zero;
        PlayerControl.LocalPlayer.RpcBinocularFreed(player, position.x, position.y, _shared.HasValue, (byte)reason);
    }

    // ---- Messages (Reactor) ----------------------------------------------------------------

    /// <summary>Un joueur près des jumelles demande à les prendre (traité par l'hôte seul).</summary>
    [MethodRpc((uint)ModRpc.BinocularRequest)]
    public static void RpcBinocularRequest(this PlayerControl player)
    {
        try
        {
            if (AmHost && ShipStatus.Instance != null) HostRequest(player.PlayerId);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : demande non traitée : {exception}");
        }
    }

    /// <summary>L'hôte donne les jumelles à ce joueur ; la vue commune est à cet endroit.</summary>
    [MethodRpc((uint)ModRpc.BinocularGrant)]
    public static void RpcBinocularGrant(this PlayerControl host, byte player, float x, float y, float halfWidth, float halfHeight)
    {
        try
        {
            if (!FromHost(host)) return;

            _occupantKnown = Settings.BinocularsOneAtATime ? player : _occupantKnown;
            ClearWait();
            if (halfWidth > 0f && halfHeight > 0f) Viewers[player] = new BinocularView(x, y, halfWidth, halfHeight);

            var local = PlayerControl.LocalPlayer;
            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : l'hôte les donne à {NameOf(player)} (vue en ({x:0.00} ; {y:0.00})).");
            if (local == null || local.PlayerId != player || _localViewing) return;

            OpenGranted(local);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : accord de l'hôte mal appliqué : {exception}");
        }
    }

    /// <summary>Ce joueur vient d'ouvrir la fenêtre des jumelles : où il regarde, et quelle surface.</summary>
    [MethodRpc((uint)ModRpc.BinocularOpened)]
    public static void RpcBinocularOpened(this PlayerControl viewer, float x, float y, float halfWidth, float halfHeight)
    {
        try
        {
            Viewers[viewer.PlayerId] = new BinocularView(x, y, halfWidth, halfHeight);
            ProjetMogus.Journal.GameJournal.Action("binoculars_start", viewer);
            _knownHalf = (halfWidth, halfHeight);
            _shared = new Vector2(x, y);
            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : {NameOf(viewer.PlayerId)} regarde, zone vue {Viewers[viewer.PlayerId]}.");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : ouverture d'un autre joueur mal notée : {exception}");
        }
    }

    /// <summary>La vue de ce joueur a bougé.</summary>
    [MethodRpc((uint)ModRpc.BinocularMove)]
    public static void RpcBinocularMove(this PlayerControl viewer, float x, float y, float halfWidth, float halfHeight)
    {
        if (!Viewers.ContainsKey(viewer.PlayerId)) return;

        Viewers[viewer.PlayerId] = new BinocularView(x, y, halfWidth, halfHeight);
        _shared = new Vector2(x, y);
    }

    /// <summary>Ce joueur quitte les jumelles ; il laisse la vue à cet endroit.</summary>
    [MethodRpc((uint)ModRpc.BinocularRelease)]
    public static void RpcBinocularRelease(this PlayerControl viewer, float x, float y, bool hasPosition)
    {
        try
        {
            var id = viewer.PlayerId;
            Viewers.Remove(id);
            ProjetMogus.Journal.GameJournal.Action("binoculars_end", viewer);

            // Un joueur éjecté (remplacé entre-temps) ne déplace pas la vue du nouvel occupant.
            var keeps = hasPosition && (_occupantKnown == id || _occupantKnown == BinocularArbiter.Nobody || !Settings.BinocularsOneAtATime);
            if (keeps) _shared = new Vector2(x, y);
            if (_occupantKnown == id) _occupantKnown = BinocularArbiter.Nobody;

            ProjetMogusPlugin.Logger.LogInfo(
                $"Jumelles : {NameOf(id)} les quitte" + (keeps ? $", vue commune laissée en ({x:0.00} ; {y:0.00})." : " (vue commune inchangée)."));
            if (AmHost) HostRelease(id);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : départ mal noté : {exception}");
        }
    }

    /// <summary>Un joueur attend son tour : décompte d'éjection de l'occupant.</summary>
    [MethodRpc((uint)ModRpc.BinocularWait)]
    public static void RpcBinocularWait(this PlayerControl host, byte requester, byte occupant, float seconds)
    {
        if (!FromHost(host)) return;

        _waitRequester = requester;
        _waitOccupant = occupant;
        _waitEnd = Time.time + seconds;
        ProjetMogusPlugin.Logger.LogInfo($"Jumelles : {NameOf(requester)} attend les jumelles de {NameOf(occupant)} : décompte de {seconds:0.0} s.");
    }

    /// <summary>L'occupant est éjecté au profit du demandeur ; l'éjecté a ce délai.</summary>
    [MethodRpc((uint)ModRpc.BinocularEject)]
    public static void RpcBinocularEject(this PlayerControl host, byte occupant, byte requester, float cooldown)
    {
        try
        {
            if (!FromHost(host)) return;

            Viewers.Remove(occupant);
            ProjetMogus.Journal.GameJournal.Action("binoculars_ejected", occupant, requester);
            _occupantKnown = requester;
            ClearWait();

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.PlayerId != occupant) return;

            // Le délai se lit sur le bouton des jumelles, plus dans le message.
            ShowNotice(Localization.Texts.Get(Localization.TextKeys.FungleBinocularsEjectedNoCooldown));
            SetLocalCooldown(cooldown);
            DecisionJournal.Record($"Jumelles : {NameOf(occupant)} (joueur local) est éjecté au profit de {NameOf(requester)} ; délai de {cooldown:0} s ; fenêtre fermée.");
            if (_localViewing && _localMinigame != null && !_localMinigame.WasCollected) _localMinigame.Close();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Jumelles : éjection mal appliquée : {exception}");
        }
    }

    /// <summary>Décompte annulé (mort, départ, trop loin, réunion).</summary>
    [MethodRpc((uint)ModRpc.BinocularCancel)]
    public static void RpcBinocularCancel(this PlayerControl host, byte requester, byte occupant, byte reason)
    {
        if (!FromHost(host)) return;

        ClearWait();
        var local = PlayerControl.LocalPlayer;
        if (local != null && local.PlayerId == requester && (BinocularEndReason)reason != BinocularEndReason.Meeting)
        {
            ShowNotice(Localization.Texts.Get(Localization.TextKeys.FungleBinocularsCancelled));
        }

        ProjetMogusPlugin.Logger.LogInfo($"Jumelles : attente de {NameOf(requester)} annulée ({(BinocularEndReason)reason}).");
    }

    /// <summary>Demande refusée : message pour le demandeur.</summary>
    [MethodRpc((uint)ModRpc.BinocularDenied)]
    public static void RpcBinocularDenied(this PlayerControl host, byte requester, byte outcome, float seconds)
    {
        if (!FromHost(host)) return;

        var local = PlayerControl.LocalPlayer;
        if (local == null || local.PlayerId != requester) return;

        if ((BinocularRequestOutcome)outcome == BinocularRequestOutcome.DeniedCooldown) SetLocalCooldown(seconds);
        ShowNotice((BinocularRequestOutcome)outcome switch
        {
            BinocularRequestOutcome.DeniedCooldown => Localization.Texts.Format(
                Localization.TextKeys.FungleBinocularsCooldown, ("%seconds%", FungleBinocularRules.SecondsShown(seconds).ToString())),
            BinocularRequestOutcome.DeniedSomeoneWaiting => Localization.Texts.Get(Localization.TextKeys.FungleBinocularsSomeoneAlreadyWaiting),
            _ => Localization.Texts.Get(Localization.TextKeys.FungleBinocularsBusy),
        });
    }

    /// <summary>L'hôte retire ce joueur des jumelles (mort, départ, réunion, joueur de test).</summary>
    [MethodRpc((uint)ModRpc.BinocularFreed)]
    public static void RpcBinocularFreed(this PlayerControl host, byte player, float x, float y, bool hasPosition, byte reason)
    {
        if (!FromHost(host)) return;

        Viewers.Remove(player);
        ProjetMogus.Journal.GameJournal.Action("binoculars_freed", player, null, ("reason", ((BinocularEndReason)reason).ToString()));
        if (_occupantKnown == player) _occupantKnown = BinocularArbiter.Nobody;
        if (hasPosition) _shared = new Vector2(x, y);
        if (_waitOccupant == player || _waitRequester == player) ClearWait();
        ProjetMogusPlugin.Logger.LogInfo($"Jumelles : {NameOf(player)} ne les a plus ({(BinocularEndReason)reason}).");
    }

    // ---- Aides -----------------------------------------------------------------------------

    private static void OpenGranted(PlayerControl local)
    {
        var console = _pendingConsole;
        if (console == null || console.WasCollected) console = NearestConsole(local.GetTruePosition(), out _);
        if (console != null)
        {
            _openingGranted = true;
            try
            {
                console.Use();
            }
            finally
            {
                _openingGranted = false;
            }
        }

        if (_localViewing) return;

        // Parti trop loin, mort ou occupé ailleurs entre la demande et la réponse : on les rend.
        DecisionJournal.Record($"Jumelles : accordées à {NameOf(local.PlayerId)}, mais la fenêtre ne s'ouvre pas (trop loin, ou occupé ailleurs) : rendues.");
        local.RpcBinocularRelease(0f, 0f, false);
    }

    private static bool FromHost(PlayerControl sender)
    {
        var client = AmongUsClient.Instance;
        if (client != null && sender != null && sender.OwnerId == client.HostId) return true;

        ProjetMogusPlugin.Logger.LogWarning("Jumelles : message réservé à l'hôte reçu d'un autre joueur ; ignoré.");
        return false;
    }

    /// <summary>Vrai si cette console ouvre les jumelles de The Fungle.</summary>
    public static bool IsBinocularConsole(SystemConsole console) =>
        console != null && console.MinigamePrefab != null && console.MinigamePrefab.TryCast<FungleSurveillanceMinigame>() != null;

    /// <summary>Console des jumelles la plus proche de ce point.</summary>
    public static SystemConsole? NearestConsole(Vector2 from, out float distance)
    {
        if (!_consolesSearched && ShipStatus.Instance != null)
        {
            _consolesSearched = true;
            foreach (var console in ShipStatus.Instance.GetComponentsInChildren<SystemConsole>(true))
            {
                if (IsBinocularConsole(console)) Consoles.Add(console);
            }

            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : {Consoles.Count} console(s) de jumelles trouvée(s) sur la carte.");
        }

        SystemConsole? best = null;
        distance = float.MaxValue;
        foreach (var console in Consoles)
        {
            if (console == null) continue;

            var d = Vector2.Distance(from, console.transform.position);
            if (d >= distance) continue;

            best = console;
            distance = d;
        }

        return best;
    }

    private static bool IsNear(byte player, out float distance)
    {
        distance = -1f;
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(player) : null;
        var control = info != null ? info.Object : null;
        if (control == null) return false;

        var console = NearestConsole(control.GetTruePosition(), out distance);
        return console != null && FungleBinocularRules.IsNear(distance, console.usableDistance);
    }

    private static BinocularPlayerStatus StatusOf(byte player)
    {
        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(player) : null;
        if (info == null || info.Disconnected || info.Object == null) return BinocularPlayerStatus.Gone;
        return info.IsDead ? BinocularPlayerStatus.Dead : BinocularPlayerStatus.Alive;
    }

    /// <summary>Camp du joueur pour le reflet : imposteur, neutre (rôle neutre du mod) ou équipier.</summary>
    private static BinocularCamp CampOf(PlayerControl player)
    {
        var role = player.Data != null ? player.Data.Role : null;
        if (role == null) return BinocularCamp.Crewmate;
        if (role.IsImpostor) return BinocularCamp.Impostor;

        return CustomRoleManager.GetCustomRoleBehaviour(role.Role, out var custom) && custom != null && custom.Team == ModdedRoleTeams.Custom
            ? BinocularCamp.Neutral
            : BinocularCamp.Crewmate;
    }

    private static (float HalfWidth, float HalfHeight) HalfSizeOf(FungleSecurityCamera camera) =>
        camera.cam != null ? FungleBinocularRules.ViewHalfSize(camera.cam.orthographicSize, camera.cam.aspect) : EstimatedHalfSize();

    /// <summary>Taille de la vue tant que personne n'a ouvert les jumelles : d'après le modèle du mini-jeu, image carrée (512 x 512 dans le jeu).</summary>
    internal static (float HalfWidth, float HalfHeight) EstimatedHalfSize()
    {
        var console = NearestConsole(Vector2.zero, out _);
        var prefab = console != null ? console.MinigamePrefab.TryCast<FungleSurveillanceMinigame>() : null;
        var size = prefab != null && prefab.cameraOrthographicSize > 0f ? prefab.cameraOrthographicSize : 3f;
        return FungleBinocularRules.ViewHalfSize(size, 1f);
    }

    /// <summary>Centre de la vue tant que personne n'a ouvert les jumelles : le poste de guet lui-même.</summary>
    private static Vector2 EstimatedStart()
    {
        var console = NearestConsole(Vector2.zero, out _);
        return console != null ? console.transform.position : Vector2.zero;
    }

    private static Vector2? CurrentCameraPosition()
    {
        if (_localMinigame == null || _localMinigame.WasCollected || !_localMinigame) return null;

        var camera = _localMinigame.securityCamera;
        return camera != null ? ViewCenter(_localMinigame, camera) : null;
    }

    /// <summary>Ce qu'il reste à parcourir à la fenêtre avant la fin de son animation d'ouverture.</summary>
    private static Vector2 RemainingSlide(FungleSurveillanceMinigame minigame)
    {
        if (minigame.TransType != TransitionType.SlideBottom) return Vector2.zero;

        var window = minigame.transform;
        var local = window.localPosition;
        var target = minigame.TargetPosition;
        var left = new Vector3(target.x - local.x, target.y - local.y, 0f);
        return window.parent != null ? window.parent.TransformVector(left) : left;
    }

    /// <summary>Centre de la vue sur la carte, une fois la fenêtre en place.</summary>
    private static Vector2 ViewCenter(FungleSurveillanceMinigame minigame, FungleSecurityCamera camera)
    {
        Vector2 now = camera.transform.position;
        return now + RemainingSlide(minigame);
    }

    /// <summary>Place la vue pour qu'elle soit à cet endroit une fois la fenêtre en place.</summary>
    private static void Place(FungleSurveillanceMinigame minigame, FungleSecurityCamera camera, Vector2 position)
    {
        var slide = RemainingSlide(minigame);
        var (x, y) = FungleBinocularRules.CameraDuringOpening(position.x, position.y, slide.x, slide.y);
        var transform = camera.transform;
        transform.position = new Vector3(x, y, transform.position.z);
        if (camera.rigidbody != null) camera.rigidbody.position = new Vector2(x, y);
    }

    // Première image après l'ouverture, avant tout déplacement par le joueur : la vue est-elle bien
    // là où on l'attendait ? Sinon on la remet en place, et le journal le dit.
    private static void CheckOpening(FungleSurveillanceMinigame minigame, FungleSecurityCamera camera)
    {
        if (!_openingTarget.HasValue) return;

        var target = _openingTarget.Value;
        _openingTarget = null;
        Vector2 actual = camera.transform.position;
        var gap = Vector2.Distance(actual, target);
        if (gap <= 0.1f)
        {
            ProjetMogusPlugin.Logger.LogInfo($"Jumelles : fenêtre ouverte, vue en ({actual.x:0.00} ; {actual.y:0.00}) comme prévu.");
            return;
        }

        if (_openingShared) Place(minigame, camera, target);
        DecisionJournal.Record(
            $"Jumelles : fenêtre ouverte, vue en ({actual.x:0.00} ; {actual.y:0.00}) au lieu de ({target.x:0.00} ; {target.y:0.00}), écart {gap:0.00} : " +
            (_openingShared ? "remise en place." : "laissée au jeu."));
    }

    /// <summary>Contour que la vue ne doit pas franchir : la ligne « SecurityBoundary » de la carte.</summary>
    private static List<(float X, float Y)> ReadBoundary()
    {
        if (_boundarySearched || ShipStatus.Instance == null) return Boundary;

        _boundarySearched = true;
        try
        {
            var line = ShipStatus.Instance.transform.Find("SecurityBoundary");
            var edge = line != null ? line.GetComponent<EdgeCollider2D>() : null;
            if (edge != null)
            {
                foreach (var point in edge.points)
                {
                    var world = line!.TransformPoint(point + edge.offset);
                    Boundary.Add((world.x, world.y));
                }
            }
        }
        catch (Exception exception)
        {
            Boundary.Clear();
            ProjetMogusPlugin.Logger.LogWarning($"Jumelles : limite de la vue illisible : {exception.Message}");
        }

        if (Boundary.Count >= 3) ProjetMogusPlugin.Logger.LogInfo($"Jumelles : limite de la vue lue sur la carte ({Boundary.Count} points).");
        else ProjetMogusPlugin.Logger.LogWarning("Jumelles : limite de la vue introuvable ; la vue commune n'est pas vérifiée.");
        return Boundary;
    }

    private static void ClearWait()
    {
        _waitRequester = BinocularArbiter.Nobody;
        _waitOccupant = BinocularArbiter.Nobody;
        _waitEnd = 0f;
    }

    private static string Describe(BinocularRequestOutcome outcome) => outcome switch
    {
        BinocularRequestOutcome.Granted => "accordé",
        BinocularRequestOutcome.AlreadyOccupant => "accordé de nouveau",
        BinocularRequestOutcome.CountdownStarted => "décompte d'éjection lancé",
        BinocularRequestOutcome.AlreadyWaiting => "attend déjà",
        BinocularRequestOutcome.DeniedCooldown => "refusé (délai d'éjection)",
        BinocularRequestOutcome.DeniedBusy => "refusé (occupées)",
        BinocularRequestOutcome.DeniedSomeoneWaiting => "refusé (quelqu'un attend déjà)",
        _ => outcome.ToString(),
    };

    internal static string NameOf(byte playerId)
    {
        if (playerId == BinocularArbiter.Nobody) return "personne";

        var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(playerId) : null;
        return info != null ? info.PlayerName : $"joueur {playerId}";
    }

    private static string YesNo(bool value) => value ? "oui" : "non";

    private static string Format(Vector2? value) => value.HasValue ? $"({value.Value.x:0.00} ; {value.Value.y:0.00})" : "inconnue";
}
