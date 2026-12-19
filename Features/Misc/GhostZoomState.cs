using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.Hud;
using UnityEngine;

namespace ProjetMogus.Features.Misc;

/// <summary>
/// Dézoom des fantômes, chez le joueur local seul (voir <see cref="GhostZoomRules"/>) : niveau
/// de vue, taille des caméras, taille de l'interface, et affichage des deux boutons.
/// </summary>
/// <remarks>
/// Le jeu a deux caméras au même endroit : celle du jeu et celle de l'interface. Les clics sont
/// convertis par l'une et l'interface dessinée par l'autre ; si une seule s'éloignait, les clics
/// ne tomberaient plus sur les boutons ni sur les tâches. Les deux s'éloignent donc ensemble, et
/// l'interface (attachée à la caméra) est agrandie d'autant : elle garde sa taille à l'écran.
/// Les éléments de l'interface qui se replacent d'après la taille de la caméra (bords de l'écran)
/// le font comme si la vue était celle du jeu (<see cref="AspectPatches"/>).
/// Une tâche s'ouvre à côté de l'interface, pas dedans : sa fenêtre est agrandie à part, de la
/// même façon, et le fantôme la fait sans quitter la vue éloignée (demande de l'utilisateur,
/// 19 décembre 2026). La carte aussi, si le jeu ne la range pas dans l'interface.
/// </remarks>
[HarmonyPatch]
public static class GhostZoomState
{
    /// <summary>Secondes entre deux contrôles de l'affichage des boutons.</summary>
    private const float CheckInterval = 0.25f;

    private static readonly float[] NoSizes = { GhostZoomRules.BaseSize };

    // Niveau choisi par le joueur, et tailles de la vue à chaque niveau pour cette carte.
    private static int _level;
    private static float[] _sizes = NoSizes;
    private static bool _sizesReady;

    // Ce qui est appliqué à l'écran : 1 = vue du jeu.
    private static float _factor = 1f;
    private static float _size = GhostZoomRules.BaseSize;
    private static Camera? _gameCamera;
    private static Camera? _uiCamera;
    private static Transform? _hud;
    private static Vector3 _hudScale = Vector3.one;
    private static int _aspectDepth;

    // Fenêtres ouvertes hors de l'interface, agrandies à part : la tâche, et la carte si besoin.
    private static Held _task;
    private static Held _map;

    private static float _nextCheck;
    private static bool _shownOut;
    private static bool _shownIn;
    private static bool _failed;

    /// <summary>Vrai si le bouton « − » est affiché chez le joueur local.</summary>
    public static bool ShowsOut() => GhostZoomRules.ShowsOut(Allowed(), _level, _sizes.Length);

    /// <summary>Vrai si le bouton « + » est affiché chez le joueur local.</summary>
    public static bool ShowsIn() => GhostZoomRules.ShowsIn(Allowed(), _level);

    /// <summary>Clic sur « − » (vrai) ou « + » (faux).</summary>
    public static void Step(bool outward)
    {
        try
        {
            if (!Allowed())
            {
                ProjetMogusPlugin.Logger.LogInfo($"Dézoom des fantômes : clic ignoré ({WhyNot()}).");
                return;
            }

            if (HudIsBusy())
            {
                ProjetMogusPlugin.Logger.LogInfo("Dézoom des fantômes : clic ignoré, une tâche ou la carte est ouverte.");
                return;
            }

            // Tailles relues en partant de la vue du jeu : la fenêtre a pu changer de forme.
            if (_level == GhostZoomRules.Base && !ReadSizes()) return;

            var from = _level;
            var level = outward ? GhostZoomRules.Out(_level, _sizes.Length) : GhostZoomRules.In(_level);
            if (level == from) return;

            _level = level;
            ApplyView($"clic sur « {(outward ? "−" : "+")} », {GhostZoomRules.Name(from, _sizes.Length)} → {GhostZoomRules.Name(level, _sizes.Length)}");
            _nextCheck = 0f;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Dézoom des fantômes : clic non traité, vue du jeu remise : {exception}");
            Reset("erreur");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        Reset("nouvelle partie");
        _sizes = NoSizes;
        _sizesReady = false;
        _shownOut = false;
        _shownIn = false;
        _nextCheck = 0f;
        _failed = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
    public static void AfterLobbyStart() => Reset("retour au salon");

    // Une tâche s'ouvre en vue éloignée : sa fenêtre est agrandie tout de suite, sans attendre
    // l'image suivante.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Minigame), nameof(Minigame.Begin))]
    public static void AfterTaskBegin(Minigame __instance)
    {
        if (Mathf.Approximately(_factor, 1f) || _failed) return;

        try
        {
            Hold(ref _task, __instance.Pointer, __instance.transform, "tâche");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Dézoom des fantômes : fenêtre de la tâche non agrandie : {exception}");
        }
    }

    // Chez le joueur local. Vue éloignée : à chaque image, retour à la vue du jeu dès qu'une
    // réunion commence, et les fenêtres ouvertes hors de l'interface gardent leur taille à
    // l'écran. Sinon, quatre fois par seconde : les deux boutons suivent le niveau et la mort
    // du joueur.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            if (_level != GhostZoomRules.Base) KeepView();
            if (Time.time < _nextCheck) return;

            _nextCheck = Time.time + CheckInterval;
            var allowed = Allowed();
            if (_level != GhostZoomRules.Base && !allowed) Reset(WhyNot());
            if (allowed && !_sizesReady) ReadSizes();

            var showOut = GhostZoomRules.ShowsOut(allowed, _level, _sizes.Length);
            var showIn = GhostZoomRules.ShowsIn(allowed, _level);
            if (showOut == _shownOut && showIn == _shownIn) return;

            // Pas pendant une tâche ni carte ouverte : l'interface est cachée, on attend.
            if ((showOut || showIn) && HudIsBusy()) return;

            RefreshButtons(showOut, showIn);
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Dézoom des fantômes : abandonné pour cette partie, vue du jeu remise : {exception}");
            Reset("erreur");
        }
    }

    // Vue éloignée, à chaque image : rien que des lectures tant que rien ne change.
    private static void KeepView()
    {
        if (MeetingHud.Instance != null || ExileController.Instance != null)
        {
            Reset("réunion ou éjection à l'écran");
            return;
        }

        var task = Minigame.Instance;
        if (task == null) Release(ref _task);
        else if (task.Pointer != _task.Pointer) Hold(ref _task, task.Pointer, task.transform, "tâche");

        var map = MapBehaviour.Instance;
        if (map == null || !map.IsOpen) Release(ref _map);
        else if (map.Pointer != _map.Pointer) Hold(ref _map, map.Pointer, map.transform, "carte");

        // Si le jeu ou un placement d'interface interrompu a remis une autre taille, on la reprend.
        _aspectDepth = 0;
        if (_gameCamera != null && !Mathf.Approximately(_gameCamera.orthographicSize, _size)) SetCameras(_size);
    }

    // Une fenêtre vient de s'ouvrir en vue éloignée. Rangée dans l'interface, elle est déjà
    // agrandie avec elle ; sinon elle l'est ici, pour garder sa taille à l'écran.
    private static void Hold(ref Held held, IntPtr pointer, Transform window, string label)
    {
        if (held.Pointer == pointer) return;

        Release(ref held);
        held.Pointer = pointer;
        if (_hud != null && window.IsChildOf(_hud))
        {
            ProjetMogusPlugin.Logger.LogInfo($"Dézoom des fantômes : la {label} s'ouvre dans l'interface, déjà agrandie avec elle ; la vue reste éloignée.");
            return;
        }

        held.Window = window;
        held.Scale = window.localScale;
        window.localScale = new Vector3(held.Scale.x * _factor, held.Scale.y * _factor, held.Scale.z);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : la {label} s'ouvre hors de l'interface, sa fenêtre est agrandie {_factor:0.00} fois pour garder sa taille à l'écran ; la vue reste éloignée.");
    }

    // La fenêtre est refermée, ou la vue change : elle reprend sa taille si elle existe encore.
    private static void Release(ref Held held)
    {
        if (held.Pointer == IntPtr.Zero) return;

        if (held.Window != null) held.Window.localScale = held.Scale;
        held = default;
    }

    // Applique à l'écran le niveau choisi.
    private static void ApplyView(string why)
    {
        var hud = HudManager.InstanceExists ? HudManager.Instance : null;
        if (_gameCamera == null) _gameCamera = Camera.main;
        if (_uiCamera == null && hud != null) _uiCamera = hud.UICamera;
        if (_hud == null && hud != null)
        {
            _hud = hud.transform;
            _hudScale = _hud.localScale;
        }

        if (_gameCamera == null || _uiCamera == null || _hud == null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Dézoom des fantômes : caméras ou interface introuvables, la vue ne change pas ({why}).");
            _level = GhostZoomRules.Base;
            return;
        }

        Release(ref _task);
        Release(ref _map);
        _size = _sizes[Math.Clamp(_level, 0, _sizes.Length - 1)];
        _factor = GhostZoomRules.HudScale(_size, _sizes[0]);
        _aspectDepth = 0;
        SetCameras(_size);

        // En largeur et en hauteur seulement : la profondeur des éléments ne change pas.
        _hud.localScale = new Vector3(_hudScale.x * _factor, _hudScale.y * _factor, _hudScale.z);

        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : {why} ; demi-hauteur de la vue {_size:0.0} (vue du jeu {_sizes[0]:0.0}), " +
            $"interface agrandie {_factor:0.00} fois pour garder sa taille à l'écran, vue toujours centrée sur le fantôme.");
    }

    private static void SetCameras(float size)
    {
        if (_gameCamera != null) _gameCamera.orthographicSize = size;
        if (_uiCamera != null) _uiCamera.orthographicSize = size;
    }

    private static void Reset(string why)
    {
        if (_level == GhostZoomRules.Base && Mathf.Approximately(_factor, 1f)) return;

        var from = _level;
        _level = GhostZoomRules.Base;
        _factor = 1f;
        _aspectDepth = 0;
        try
        {
            _size = _sizes[0];
            SetCameras(_size);
            if (_hud != null) _hud.localScale = _hudScale;
            Release(ref _task);
            Release(ref _map);
            ProjetMogusPlugin.Logger.LogInfo(
                $"Dézoom des fantômes : vue du jeu et taille de l'interface remises ({why}), la vue était sur « {GhostZoomRules.Name(from, _sizes.Length)} ».");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Dézoom des fantômes : vue du jeu non remise ({why}) : {exception}");
        }

        _gameCamera = null;
        _uiCamera = null;
        _hud = null;
        _task = default;
        _map = default;
    }

    // Tailles de la vue pour cette carte et cette fenêtre. Lues vue du jeu à l'écran, au premier
    // besoin puis au premier clic : jamais à chaque image.
    private static bool ReadSizes()
    {
        var camera = Camera.main;
        if (camera == null) return false;

        var width = 0f;
        var height = 0f;
        if (TryMapBounds(out var bounds))
        {
            width = bounds.size.x;
            height = bounds.size.y;
        }

        _sizes = GhostZoomRules.Sizes(camera.orthographicSize, width, height, camera.aspect);
        if (!_sizesReady)
        {
            ProjetMogusPlugin.Logger.LogInfo(
                $"Dézoom des fantômes : {_sizes.Length - 1} cran(s) de dézoom sur cette carte, demi-hauteurs de vue {string.Join(" → ", Array.ConvertAll(_sizes, size => size.ToString("0.0")))} " +
                (width > 0f ? $"(carte de {width:0.0} sur {height:0.0}, d'après les salles du vaisseau)." : "(taille de la carte inconnue)."));
        }

        _sizesReady = true;
        return true;
    }

    // Les deux boutons relisent leur condition d'affichage ; la rangée du haut se resserre.
    private static void RefreshButtons(bool showOut, bool showIn)
    {
        var local = PlayerControl.LocalPlayer;
        var role = local != null && local.Data != null ? local.Data.Role : null;

        // Rôle pas encore connu : on réessaie au contrôle suivant.
        if (role == null) return;

        CustomButtonSingleton<GhostZoomOutButton>.Instance.SetActive(true, role);
        CustomButtonSingleton<GhostZoomInButton>.Instance.SetActive(true, role);
        var grid = MiraHudHelper.UiGrid;
        if (grid != null) grid.ArrangeChilds();

        _shownOut = showOut;
        _shownIn = showIn;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : bouton « − » {(showOut ? "affiché" : "caché")}, bouton « + » {(showIn ? "affiché" : "caché")} " +
            $"({(showOut || showIn ? GhostZoomRules.Name(_level, _sizes.Length) : WhyNot())}).");
    }

    private static bool HudIsBusy() =>
        Minigame.Instance != null || (MapBehaviour.Instance != null && MapBehaviour.Instance.IsOpen);

    // Étendue de la carte : l'union des salles du vaisseau.
    private static bool TryMapBounds(out Bounds bounds)
    {
        bounds = default;
        var ship = ShipStatus.Instance;
        if (ship == null || ship.AllRooms == null) return false;

        var found = false;
        foreach (var room in ship.AllRooms)
        {
            if (room == null || room.roomArea == null) continue;

            if (found) bounds.Encapsulate(room.roomArea.bounds);
            else bounds = room.roomArea.bounds;
            found = true;
        }

        return found;
    }

    private static bool Allowed()
    {
        Read(out var option, out var inGame, out var dead, out var impostor, out var busy);
        return GhostZoomRules.Allowed(option, inGame, dead, impostor, busy);
    }

    private static string WhyNot()
    {
        Read(out var option, out var inGame, out var dead, out var impostor, out var busy);
        return GhostZoomRules.WhyNot(option, inGame, dead, impostor, busy);
    }

    private static void Read(out bool option, out bool inGame, out bool dead, out bool impostor, out bool busy)
    {
        var local = PlayerControl.LocalPlayer;
        var data = local != null ? local.Data : null;
        option = OptionGroupSingleton<MiscOptions>.Instance.GhostZoom;
        inGame = ShipStatus.Instance != null && data != null;
        dead = data != null && data.IsDead;
        impostor = data != null && data.Role != null && data.Role.IsImpostor;
        busy = MeetingHud.Instance != null || ExileController.Instance != null;
    }

    // Une fenêtre agrandie à part, et sa taille d'origine pour la lui rendre.
    private struct Held
    {
        public IntPtr Pointer;
        public Transform? Window;
        public Vector3 Scale;
    }

    /// <summary>
    /// Un élément de l'interface se replace d'après la taille de la caméra (bord de l'écran) : le
    /// temps de ce calcul, les caméras reprennent la taille de la vue du jeu, puisque l'interface
    /// agrandie se mesure à cette taille-là. Sans effet tant que la vue n'est pas éloignée.
    /// </summary>
    [HarmonyPatch]
    public static class AspectPatches
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(AspectPosition), nameof(AspectPosition.OnEnable));
            yield return AccessTools.Method(typeof(AspectPosition), nameof(AspectPosition.OnResolutionChanged));
            yield return AccessTools.Method(typeof(AspectPosition), nameof(AspectPosition.AdjustPosition), Type.EmptyTypes);
            yield return AccessTools.Method(typeof(AspectPosition), nameof(AspectPosition.AdjustPosition), new[] { typeof(float) });
        }

        [HarmonyPrefix]
        public static void Before(out bool __state)
        {
            __state = !Mathf.Approximately(_factor, 1f);
            if (__state && _aspectDepth++ == 0) SetCameras(_sizes[0]);
        }

        [HarmonyPostfix]
        public static void After(bool __state)
        {
            if (__state && --_aspectDepth <= 0)
            {
                _aspectDepth = 0;
                SetCameras(_size);
            }
        }
    }
}
