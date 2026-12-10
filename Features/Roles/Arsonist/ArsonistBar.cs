using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Bandeau du Pyromane, en bas au centre de l'écran, en jeu et en réunion : un personnage par
/// autre joueur, sans accessoires, dans sa couleur. Luminosité normale : arrosé ; atténuée : pas
/// encore arrosé ; sombre : mort ou parti. Les morts n'y apparaissent qu'à la réunion (voir
/// <see cref="ArsonistRules.RefreshesKnownDead"/>). Seul le Pyromane vivant le voit.
/// </summary>
/// <remarks>
/// Les personnages sont des copies du modèle de l'écran d'introduction du jeu
/// (<c>HudManager.IntroPrefab.PlayerPrefab</c>), comme Better Other Roles.
/// </remarks>
public static class ArsonistBar
{
    // Taille d'un personnage et écart entre deux, en unités de l'interface.
    private const float Scale = 0.3f;
    private const float Spacing = 0.42f;

    // Hauteur du bandeau, depuis le bas de l'écran : au-dessus du nom de la salle en jeu ; sous
    // les cases de vote en réunion.
    private const float RoundHeight = 0.75f;
    private const float MeetingHeight = 0.3f;

    private static readonly HashSet<byte> KnownDead = new();
    private static readonly Dictionary<byte, PoolablePlayer> Icons = new();
    private static readonly Dictionary<byte, DouseIconState> Shown = new();
    private static readonly List<byte> Order = new();
    private static readonly List<byte> Gone = new();

    private static GameObject? _root;
    private static bool _wasInMeetingOrExile;
    private static bool? _placedInMeeting;
    private static bool _layoutDirty;
    private static bool _logged;

    /// <summary>Remise à zéro au début de la partie.</summary>
    public static void Reset()
    {
        if (_root != null) Object.Destroy(_root);
        _root = null;
        KnownDead.Clear();
        Icons.Clear();
        Shown.Clear();
        Order.Clear();
        _wasInMeetingOrExile = false;
        _placedInMeeting = null;
        _layoutDirty = false;
        _logged = false;
    }

    /// <summary>
    /// Tient à jour les morts connus, à chaque image et chez tous les joueurs (le rôle peut
    /// changer en cours de partie avec l'outil de test).
    /// </summary>
    public static void Track()
    {
        var inMeetingOrExile = MeetingHud.Instance != null || ExileController.Instance != null;
        if (ArsonistRules.RefreshesKnownDead(inMeetingOrExile, _wasInMeetingOrExile))
        {
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == null || player.Data == null || !player.Data.IsDead) continue;
                if (KnownDead.Add(player.PlayerId))
                {
                    ProjetMogusPlugin.Logger.LogInfo($"Pyromane : bandeau, {player.Data.PlayerName} est désormais montré mort (appris {(inMeetingOrExile ? "en réunion" : "à la fin de l'élimination")}).");
                }
            }
        }

        _wasInMeetingOrExile = inMeetingOrExile;
    }

    /// <summary>Affiche le bandeau du Pyromane local.</summary>
    public static void Show(byte arsonistId)
    {
        var hud = HudManager.Instance;
        if (hud == null || hud.IntroPrefab == null || hud.IntroPrefab.PlayerPrefab == null) return;

        if (_root == null)
        {
            _root = new GameObject("ProjetMogusArsonistBar");
            _root.layer = hud.gameObject.layer;
            _placedInMeeting = null;
        }

        if (!_root.activeSelf) _root.SetActive(true);

        var meeting = MeetingHud.Instance;
        Place(hud, meeting);
        SyncIcons(hud, arsonistId);
        if (_layoutDirty) Layout();

        foreach (var (id, icon) in Icons)
        {
            var info = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
            var state = ArsonistRules.IconState(KnownDead.Contains(id), info == null || info.Disconnected, ArsonistState.IsDoused(id));
            if (Shown.TryGetValue(id, out var shown) && shown == state) continue;

            Shown[id] = state;
            Tint(icon, ArsonistRules.Brightness(state));
        }
    }

    /// <summary>Cache le bandeau.</summary>
    public static void Hide()
    {
        if (_root != null && _root.activeSelf) _root.SetActive(false);
    }

    // En réunion, le bandeau passe dans la fenêtre de réunion pour être dessiné par-dessus.
    private static void Place(HudManager hud, MeetingHud? meeting)
    {
        var inMeeting = meeting != null;
        if (_placedInMeeting == inMeeting) return;

        _placedInMeeting = inMeeting;
        var parent = inMeeting ? meeting!.transform : hud.transform;
        _root!.transform.SetParent(parent, false);

        var camera = Camera.main;
        var bottom = camera != null ? -camera.orthographicSize : -3f;
        _root.transform.localPosition = new Vector3(0f, bottom + (inMeeting ? MeetingHeight : RoundHeight), -20f);
        _root.transform.localScale = Vector3.one;

        if (!_logged)
        {
            _logged = true;
            var room = hud.roomTracker != null && hud.roomTracker.text != null ? hud.roomTracker.text.transform.localPosition.ToString() : "inconnu";
            ProjetMogusPlugin.Logger.LogInfo($"Pyromane : bandeau créé (bas de l'écran à {bottom:0.00}, nom de la salle à {room}).");
        }

        ProjetMogusPlugin.Logger.LogInfo($"Pyromane : bandeau placé {(inMeeting ? "dans la réunion" : "dans l'interface de jeu")}.");
    }

    // Un personnage par autre joueur présent dans la partie ; ceux qui ont disparu sont retirés.
    private static void SyncIcons(HudManager hud, byte arsonistId)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null || player.PlayerId == arsonistId || Icons.ContainsKey(player.PlayerId)) continue;

            var icon = Create(hud, player.Data);
            if (icon == null) continue;

            Icons[player.PlayerId] = icon;
            Order.Add(player.PlayerId);
            _layoutDirty = true;
        }

        Gone.Clear();
        foreach (var (id, icon) in Icons)
        {
            if (icon == null || id == arsonistId) Gone.Add(id);
        }

        foreach (var id in Gone)
        {
            if (Icons.TryGetValue(id, out var icon) && icon != null) Object.Destroy(icon.gameObject);
            Icons.Remove(id);
            Shown.Remove(id);
            Order.Remove(id);
            _layoutDirty = true;
        }
    }

    private static PoolablePlayer? Create(HudManager hud, NetworkedPlayerInfo data)
    {
        try
        {
            var icon = Object.Instantiate(hud.IntroPrefab.PlayerPrefab, _root!.transform);
            icon.gameObject.name = $"ProjetMogusArsonistIcon{data.PlayerId}";

            // Couleur du joueur, sans chapeau, tenue, visière ni familier.
            var outfit = new NetworkedPlayerInfo.PlayerOutfit
            {
                ColorId = data.DefaultOutfit != null ? data.DefaultOutfit.ColorId : 0,
                HatId = HatData.EmptyId,
                SkinId = SkinData.EmptyId,
                VisorId = VisorData.EmptyId,
                PetId = PetData.EmptyId,
                NamePlateId = NamePlateData.EmptyId,
                PlayerName = string.Empty,
            };
            icon.UpdateFromPlayerOutfit(outfit, PlayerMaterial.MaskType.None, false, false, null, true);
            icon.ToggleName(false);
            icon.SetFlipX(false);
            icon.transform.localScale = Vector3.one * Scale;
            return icon;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Pyromane : personnage du bandeau non créé pour {data.PlayerName} : {exception}");
            return null;
        }
    }

    // Personnages côte à côte, centrés, dans l'ordre des joueurs.
    private static void Layout()
    {
        _layoutDirty = false;
        Order.Sort();
        var start = -(Order.Count - 1) * Spacing / 2f;
        for (var i = 0; i < Order.Count; i++)
        {
            if (Icons.TryGetValue(Order[i], out var icon) && icon != null)
            {
                icon.transform.localPosition = new Vector3(start + i * Spacing, 0f, 0f);
            }
        }
    }

    private static void Tint(PoolablePlayer icon, float brightness)
    {
        foreach (var renderer in icon.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var alpha = renderer.color.a;
            renderer.color = new Color(brightness, brightness, brightness, alpha);
        }
    }
}
