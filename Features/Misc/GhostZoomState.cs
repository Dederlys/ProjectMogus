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
/// le font comme si la vue était celle du jeu (<see cref="AspectPatches"/>), et les rangées de
/// boutons se rangent comme si l'interface avait sa taille normale (<see cref="GridPatches"/>).
/// Le fantôme fait ses tâches sans quitter la vue éloignée (demande de l'utilisateur,
/// 19 décembre 2026). Une tâche mêle distances du monde et tailles dans sa fenêtre : elle n'est
/// juste que si rien n'est agrandi. Agrandir sa fenêtre cassait presque toutes les tâches où l'on
/// glisse quelque chose (quinze sur dix-sept essayées le 20 décembre 2026 ; les corrections tâche
/// par tâche de ce jour-là sont gardées dans docs/reserve). Tant qu'une tâche est ouverte, les
/// caméras et l'interface reprennent donc leur taille normale, et le décor éloigné est dessiné
/// derrière par une caméra à part (« mode tâche », décision de l'utilisateur, 20 décembre 2026).
/// La carte, elle, est agrandie à part si le jeu ne la range pas dans l'interface.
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
    // Fenêtre « taille normale » ouverte le temps d'un placement d'interface (voir Enter).
    private static int _baseDepth;
    private static bool _hudAtBase;

    // Une ligne de journal par changement de vue pour le rangement d'une rangée de boutons.
    private static bool _gridLogged;

    // Mode tâche : la tâche ouverte, la caméra qui dessine le décor éloigné, et ce que dessinait
    // la caméra du jeu avant qu'on le lui retire.
    private static bool _taskMode;
    private static Transform? _taskWindow;
    private static Camera? _far;
    private static int _mainMask;
    private static CameraClearFlags _mainClear;

    // La carte, si elle s'ouvre hors de l'interface : agrandie à part.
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

    // Une tâche s'ouvre en vue éloignée : mode tâche avant que le jeu ne la prépare, pour qu'elle
    // se construise comme dans le jeu.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Minigame), nameof(Minigame.Begin))]
    public static void BeforeTaskBegin(Minigame __instance)
    {
        if (_level == GhostZoomRules.Base || _failed) return;

        try
        {
            EnterTaskMode(__instance.transform);
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Dézoom des fantômes : mode tâche non pris à l'ouverture : {exception}");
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

        // Mode tâche tant qu'une tâche est ouverte, et jusqu'à la fin de son animation de
        // fermeture : sa fenêtre existe encore alors que le jeu ne la compte plus.
        var task = Minigame.Instance;
        if (task != null)
        {
            if (!_taskMode || _taskWindow != task.transform) EnterTaskMode(task.transform);
        }
        else if (_taskMode && !GhostZoomRules.TaskMode(farView: true, taskOpen: false, windowStillThere: _taskWindow != null))
        {
            LeaveTaskMode();
        }

        var map = MapBehaviour.Instance;
        if (map == null || !map.IsOpen) Release(ref _map);
        else if (map.Pointer != _map.Pointer) Hold(ref _map, map.Pointer, map.transform, "carte");

        Refit(ref _map, "carte");

        // Si le jeu ou un placement d'interface interrompu a remis une autre taille, on la reprend.
        _baseDepth = 0;
        _hudAtBase = false;
        var wanted = _taskMode ? _sizes[0] : _size;
        if (_gameCamera != null && !Mathf.Approximately(_gameCamera.orthographicSize, wanted)) SetCameras(wanted);
        if (_hud != null && !Mathf.Approximately(_hud.localScale.x, _hudScale.x * _factor)) ScaleHud(_factor);
    }

    // Une tâche s'ouvre en vue éloignée : les caméras et l'interface reprennent leur taille
    // normale, la caméra du jeu ne dessine plus le décor, et une caméra à part le dessine à la
    // taille de la vue éloignée. La tâche tourne alors exactement comme dans le jeu.
    private static void EnterTaskMode(Transform window)
    {
        if (_gameCamera == null || _uiCamera == null || _hud == null) return;

        _taskWindow = window;
        if (_taskMode) return;

        // Copie de la caméra du jeu telle qu'elle est : mêmes calques, taille de la vue éloignée.
        if (_far == null)
        {
            var holder = new GameObject("CameraVueEloignee");
            _far = holder.AddComponent<Camera>();
        }

        _far.CopyFrom(_gameCamera);
        var place = _far.transform;
        if (place.parent != _gameCamera.transform) place.SetParent(_gameCamera.transform, false);
        place.localPosition = Vector3.zero;
        place.localRotation = Quaternion.identity;
        place.localScale = Vector3.one;
        _far.orthographicSize = _size;
        _far.depth = _gameCamera.depth - 0.1f;
        _far.enabled = true;

        // La caméra du jeu ne garde que les calques de la tâche, au cas où ce serait elle qui la
        // dessine ; elle n'efface plus l'image, pour laisser le décor éloigné dessous.
        _mainMask = _gameCamera.cullingMask;
        _mainClear = _gameCamera.clearFlags;
        var taskLayers = LayersOf(window);
        var kept = _mainMask & taskLayers;
        _gameCamera.cullingMask = kept;
        _gameCamera.clearFlags = CameraClearFlags.Depth;

        var from = _factor;
        _taskMode = true;
        _factor = 1f;
        _baseDepth = 0;
        _hudAtBase = false;
        SetCameras(_sizes[0]);
        ScaleHud(1f);

        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : la tâche « {window.name} » s'ouvre en vue éloignée ; caméras et interface reprennent leur taille normale pour elle " +
            $"(l'interface était agrandie {from:0.00} fois), le décor éloigné (demi-hauteur {_size:0.0}) est dessiné par une caméra à part. " +
            $"Calques : caméra du jeu {_mainMask:X}, interface {_uiCamera.cullingMask:X}, tâche {taskLayers:X}, " +
            (kept == 0 ? "la caméra du jeu ne dessine plus rien." : $"la caméra du jeu garde {kept:X} (elle dessine la tâche)."));
    }

    // La fenêtre de la tâche n'existe plus : retour à la vue éloignée.
    private static void LeaveTaskMode()
    {
        StopBackdrop();
        _factor = GhostZoomRules.HudScale(_size, _sizes[0]);
        _baseDepth = 0;
        _hudAtBase = false;
        SetCameras(_size);
        ScaleHud(_factor);
        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : la tâche est fermée ; vue éloignée remise (demi-hauteur {_size:0.0}), interface agrandie {_factor:0.00} fois.");
    }

    // La caméra du jeu retrouve ce qu'elle dessinait, la caméra à part s'éteint.
    private static void StopBackdrop()
    {
        if (!_taskMode) return;

        _taskMode = false;
        _taskWindow = null;
        if (_gameCamera != null)
        {
            _gameCamera.cullingMask = _mainMask;
            _gameCamera.clearFlags = _mainClear;
        }

        if (_far != null) _far.enabled = false;
    }

    // Calques de tout ce que la tâche affiche.
    private static int LayersOf(Transform window)
    {
        var layers = 1 << window.gameObject.layer;
        foreach (var renderer in window.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer != null) layers |= 1 << renderer.gameObject.layer;
        }

        return layers;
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
        held.Applied = window.localScale;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : la {label} s'ouvre hors de l'interface, sa fenêtre est agrandie {_factor:0.00} fois pour garder sa taille à l'écran ; la vue reste éloignée.");
    }

    // Le jeu a redonné une taille à la fenêtre agrandie (animation d'ouverture qui finit sur sa
    // taille normale : les constantes vitales s'ouvraient toutes petites, vu le 20 décembre 2026).
    // Cette taille devient sa taille d'origine, et la fenêtre est agrandie de nouveau.
    private static void Refit(ref Held held, string label)
    {
        if (held.Window == null) return;

        var now = held.Window.localScale;
        if (Mathf.Approximately(now.x, held.Applied.x) && Mathf.Approximately(now.y, held.Applied.y)) return;

        held.Scale = now;
        held.Window.localScale = new Vector3(now.x * _factor, now.y * _factor, now.z);
        held.Applied = held.Window.localScale;
        if (held.Refitted) return;

        // Une fois par fenêtre : une animation change la taille à chaque image.
        held.Refitted = true;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : le jeu a redonné sa taille à la fenêtre de la {label} (animation d'ouverture) ; elle est agrandie de nouveau {_factor:0.00} fois.");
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

        StopBackdrop();
        Release(ref _map);
        _size = _sizes[Math.Clamp(_level, 0, _sizes.Length - 1)];
        _factor = GhostZoomRules.HudScale(_size, _sizes[0]);
        _baseDepth = 0;
        _hudAtBase = false;
        _gridLogged = false;
        SetCameras(_size);
        ScaleHud(_factor);

        ProjetMogusPlugin.Logger.LogInfo(
            $"Dézoom des fantômes : {why} ; demi-hauteur de la vue {_size:0.0} (vue du jeu {_sizes[0]:0.0}), " +
            $"interface agrandie {_factor:0.00} fois pour garder sa taille à l'écran, vue toujours centrée sur le fantôme.");
    }

    private static void SetCameras(float size)
    {
        if (_gameCamera != null) _gameCamera.orthographicSize = size;
        if (_uiCamera != null) _uiCamera.orthographicSize = size;
    }

    // En largeur et en hauteur seulement : la profondeur des éléments ne change pas.
    private static void ScaleHud(float factor)
    {
        if (_hud != null) _hud.localScale = new Vector3(_hudScale.x * factor, _hudScale.y * factor, _hudScale.z);
    }

    private static void Reset(string why)
    {
        if (_level == GhostZoomRules.Base && Mathf.Approximately(_factor, 1f)) return;

        var from = _level;
        _level = GhostZoomRules.Base;
        _factor = 1f;
        _baseDepth = 0;
        _hudAtBase = false;
        try
        {
            StopBackdrop();
            _size = _sizes[0];
            SetCameras(_size);
            if (_hud != null) _hud.localScale = _hudScale;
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
        _taskMode = false;
        _taskWindow = null;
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
        _taskMode || Minigame.Instance != null || (MapBehaviour.Instance != null && MapBehaviour.Instance.IsOpen);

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

        // Taille que le mod lui a donnée, pour voir si le jeu l'a changée ensuite.
        public Vector3 Applied;
        public bool Refitted;
    }

    // Ouvre une fenêtre « taille normale » : les caméras reprennent la taille de la vue du jeu,
    // et l'interface sa taille normale si le placement en dépend. Sans effet en vue du jeu.
    private static bool Enter(bool hudToo)
    {
        if (Mathf.Approximately(_factor, 1f)) return false;

        if (_baseDepth++ == 0) SetCameras(_sizes[0]);
        if (hudToo && !_hudAtBase)
        {
            _hudAtBase = true;
            ScaleHud(1f);
        }

        return true;
    }

    private static void Exit(bool entered)
    {
        if (!entered || --_baseDepth > 0) return;

        _baseDepth = 0;
        SetCameras(_size);
        if (!_hudAtBase) return;

        _hudAtBase = false;
        ScaleHud(_factor);
    }

    private static int ActiveCells(Transform row)
    {
        var count = 0;
        for (var index = 0; index < row.childCount; index++)
        {
            if (row.GetChild(index).gameObject.activeSelf) count++;
        }

        return count;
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

            // Le calcul sans objet, qui lit la caméra du jeu : la liste des tâches s'en sert à
            // chaque image, et sortait de l'écran dès le premier cran (vu le 20 décembre 2026).
            yield return AccessTools.Method(
                typeof(AspectPosition),
                nameof(AspectPosition.ComputePosition),
                new[] { typeof(AspectPosition.EdgeAlignments), typeof(Vector3) });
        }

        [HarmonyPrefix]
        public static void Before(out bool __state) => __state = Enter(hudToo: false);

        [HarmonyPostfix]
        public static void After(bool __state) => Exit(__state);
    }

    /// <summary>
    /// Une rangée de boutons se range quand son nombre de cases affichées change (bouton affiché,
    /// caché ou ajouté). Le jeu le fait de lui-même, 50 fois par seconde au plus, et place alors
    /// ses cases à la taille normale de l'interface : rangée pendant que l'interface est agrandie,
    /// la rangée se resserrait d'autant, jusqu'à s'empiler sur la carte entière, et ne se
    /// replaçait qu'au retour à la vue du jeu (captures du 20 décembre 2026 : écart réduit de
    /// moitié en vue doublée). Le temps du rangement, l'interface et les caméras reprennent donc
    /// leur taille normale ; mesuré au journal le même jour, la case que le jeu range alors tombe
    /// à sa place. Couvrir le seul rangement demandé ne suffisait pas : c'est le contrôle que le
    /// jeu fait de lui-même qui déplaçait les cases. La fenêtre n'est ouverte que si le nombre de
    /// cases a changé ; sans effet tant que la vue n'est pas éloignée.
    /// </summary>
    [HarmonyPatch]
    public static class GridPatches
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GridArrange), nameof(GridArrange.FixedUpdate));
            yield return AccessTools.Method(typeof(GridArrange), nameof(GridArrange.CheckCurrentChildren));
            yield return AccessTools.Method(typeof(GridArrange), nameof(GridArrange.ArrangeChilds));
        }

        [HarmonyPrefix]
        public static void Before(GridArrange __instance, MethodBase __originalMethod, out bool __state)
        {
            __state = false;
            if (Mathf.Approximately(_factor, 1f)) return;

            // Un rangement demandé passe toujours ; le contrôle du jeu, seulement s'il va ranger.
            var cells = __instance.cells;
            var known = cells != null ? cells.Count : -1;
            var shown = ActiveCells(__instance.transform);
            if (shown == known && __originalMethod.Name != nameof(GridArrange.ArrangeChilds)) return;

            __state = Enter(hudToo: true);
            if (!__state || _gridLogged) return;

            _gridLogged = true;
            ProjetMogusPlugin.Logger.LogInfo(
                $"Dézoom des fantômes : la rangée de boutons « {__instance.name} » se range en vue éloignée ({known} case(s) rangée(s), {shown} affichée(s)) ; " +
                $"l'interface et les caméras reprennent leur taille normale le temps du rangement, puis l'interface est agrandie {_factor:0.00} fois " +
                "(sinon ses boutons se resserrent d'autant).");
        }

        [HarmonyPostfix]
        public static void After(bool __state) => Exit(__state);
    }
}
