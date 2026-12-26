using System;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Flèche noire qui guide le Ninja vers le joueur qu'il a marqué, ou vers son corps s'il est
/// mort entre-temps. Elle n'existe que chez le Ninja, derrière le réglage « Flèche vers le
/// joueur marqué ». C'est la flèche du jeu (celle des sabotages), avec l'image de flèche du mod
/// montrée sans teinte (<see cref="Visuals.DarkArrow"/>) : noire à bord clair dans les deux versions.
/// </summary>
[HarmonyPatch]
public static class NinjaArrow
{
    private static GameObject? _arrow;
    private static ArrowBehaviour? _behaviour;
    private static SpriteRenderer? _renderer;
    private static bool _hasImage;
    private static bool _shown;
    private static bool _failed;

    // Corps du joueur marqué, cherché deux fois par seconde au plus tant qu'il n'est pas trouvé.
    private static DeadBody? _body;
    private static int _bodyOf = -1;
    private static float _nextBodySearch;

    // Nouvelle partie : une erreur de la précédente ne prive pas celle-ci de la flèche.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        _failed = false;
        _body = null;
        _bodyOf = -1;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static void AfterHudUpdate()
    {
        if (_failed) return;

        try
        {
            var target = Target(out var name);
            if (target.HasValue) Show(target.Value, name);
            else Hide();
        }
        catch (Exception exception)
        {
            _failed = true;
            ProjetMogusPlugin.Logger.LogError($"Ninja : flèche abandonnée pour cette partie : {exception}");
        }
    }

    /// <summary>Point visé par la flèche, ou rien si elle ne doit pas s'afficher.</summary>
    private static Vector3? Target(out string name)
    {
        name = string.Empty;
        var local = PlayerControl.LocalPlayer;
        var marked = NinjaButton.Marked;
        if (local == null || local.Data == null || marked == null || marked.Data == null) return null;

        var show = NinjaRules.ShowsArrow(
            OptionGroupSingleton<NinjaOptions>.Instance.ArrowToMarked,
            NinjaRole.Is(local.Data),
            !local.Data.IsDead,
            MeetingHud.Instance != null);
        if (!show) return null;

        name = marked.Data.PlayerName;
        if (!marked.Data.IsDead) return marked.transform.position;

        if (_bodyOf != marked.PlayerId)
        {
            _bodyOf = marked.PlayerId;
            _body = null;
            _nextBodySearch = 0f;
        }

        if (_body == null && Time.time >= _nextBodySearch)
        {
            _nextBodySearch = Time.time + 0.5f;
            // Relevé commun des corps, pas une recherche dans toute la scène.
            foreach (var body in Corpses.Current())
            {
                if (body == null || body.ParentId != marked.PlayerId) continue;

                _body = body;
                break;
            }
        }

        return _body != null ? _body.transform.position : null;
    }

    private static void Show(Vector3 target, string name)
    {
        if (_arrow == null || _behaviour == null)
        {
            // Couche de l'interface, comme les flèches du jeu.
            _arrow = new GameObject("ProjetMogusNinjaArrow") { layer = 5 };
            _renderer = _arrow.AddComponent<SpriteRenderer>();
            _behaviour = _arrow.AddComponent<ArrowBehaviour>();
            _behaviour.image = _renderer;
            _hasImage = false;
        }

        // L'image peut ne pas être prête à la création de la flèche : redemandée tant qu'elle manque.
        if (!_hasImage && _renderer != null)
        {
            var image = Visuals.DarkArrow();
            if (image != null)
            {
                _renderer.sprite = image;
                _hasImage = true;
            }
        }

        _behaviour.target = target;
        if (!_arrow.activeSelf) _arrow.SetActive(true);
        if (_shown) return;

        _shown = true;
        ProjetMogusPlugin.Logger.LogInfo($"Ninja : flèche vers {name} affichée (joueur marqué ; réglage actif).");
    }

    private static void Hide()
    {
        if (_arrow != null && _arrow.activeSelf) _arrow.SetActive(false);
        if (!_shown) return;

        _shown = false;
        ProjetMogusPlugin.Logger.LogInfo("Ninja : flèche retirée (plus de marque, réunion, Ninja mort ou réglage coupé).");
    }
}
