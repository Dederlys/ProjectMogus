using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Roles.Arsonist;

/// <summary>
/// Bandeau du Pyromane, en bas à gauche de l'écran en jeu (coin laissé libre de boutons, demande
/// de l'utilisateur le 10 décembre 2026) et en bas au centre en réunion : un personnage par
/// autre joueur, sans accessoires, dans sa couleur. Luminosité normale : arrosé ; atténuée : pas
/// encore arrosé ; tout noir : mort ou parti, arrosé ou non. Les morts n'y apparaissent qu'à la réunion (voir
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

    // Hauteur du bandeau, depuis le bas de l'écran : dans le coin en jeu ; sous les cases de
    // vote en réunion. Marge depuis le bord gauche en jeu.
    private const float RoundHeight = 0.4f;
    private const float MeetingHeight = 0.3f;
    private const float LeftMargin = 0.45f;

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
        if (_layoutDirty)
        {
            Layout();
            Position();
        }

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
        _root.transform.localScale = Vector3.one;
        Position();

        var camera = Camera.main;
        var bottom = camera != null ? -camera.orthographicSize : -3f;

        if (!_logged)
        {
            _logged = true;
            var room = hud.roomTracker != null && hud.roomTracker.text != null ? hud.roomTracker.text.transform.localPosition.ToString() : "inconnu";
            ProjetMogusPlugin.Logger.LogInfo($"Pyromane : bandeau créé (bas de l'écran à {bottom:0.00}, nom de la salle à {room}).");
        }

        ProjetMogusPlugin.Logger.LogInfo($"Pyromane : bandeau placé {(inMeeting ? "dans la réunion" : "dans l'interface de jeu")}.");
    }

    // En jeu, collé au bord gauche ; en réunion, centré. Refait quand le nombre de personnages
    // change ou que le bandeau change de parent.
    private static void Position()
    {
        if (_root == null || _placedInMeeting is not { } inMeeting) return;

        var camera = Camera.main;
        var half = camera != null ? camera.orthographicSize : 3f;
        var aspect = camera != null ? camera.aspect : 16f / 9f;
        var width = Math.Max(0, Order.Count - 1) * Spacing;
        var x = inMeeting ? 0f : -half * aspect + LeftMargin + (width / 2f);
        _root.transform.localPosition = new Vector3(x, -half + (inMeeting ? MeetingHeight : RoundHeight), -20f);
    }

    // Un personnage par autre joueur présent dans la partie ; ceux qui ont disparu sont retirés.
    private static void SyncIcons(HudManager hud, byte arsonistId)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null || player.PlayerId == arsonistId || Icons.ContainsKey(player.PlayerId)) continue;

            Icons[player.PlayerId] = Create(hud, player.Data);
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

    // Un personnage qui ne se crée pas arrête le bandeau pour la partie (une ligne au journal,
    // écrite par le suivi) : retenté à chaque image, il écrivait une erreur par image et
    // laissait une copie inachevée à chaque essai.
    private static PoolablePlayer Create(HudManager hud, NetworkedPlayerInfo data)
    {
        PoolablePlayer? icon = null;
        try
        {
            icon = Object.Instantiate(hud.IntroPrefab.PlayerPrefab, _root!.transform);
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
            if (icon != null) Object.Destroy(icon.gameObject);
            throw new InvalidOperationException($"personnage du bandeau non créé pour le joueur {data.PlayerId}", exception);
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
