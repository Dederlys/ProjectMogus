using System;
using System.Collections;
using System.Collections.Generic;
using MiraAPI.Hud;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Fait défiler les cases d'une fenêtre de choix (Devin, outil « Rôle ») quand il y en a plus de
/// 15, à la place des pages (demande de l'utilisateur, 7 décembre 2026) : molette, glissement à la
/// souris ou au doigt, barre à droite. Les décisions suivent <see cref="ScrollListRules"/>.
/// </summary>
/// <remarks>
/// MiraAPI range toutes les cases dans la grille, celles en trop sous la fenêtre. Une case sortie
/// est effacée puis écartée loin de l'écran : pas de masque à poser sur les images et les textes
/// du jeu, et elle ne reçoit plus de clic.
/// </remarks>
public sealed class ScrollList
{
    private const float Away = 100f;
    private const float BarWidth = 0.05f;

    private static ScrollList? _current;
    private static Sprite? _white;

    private readonly CustomPhoneMenu _menu;
    private readonly List<(ShapeshifterPanel Panel, Vector3 Place)> _cases = new();
    private readonly float _rowHeight;
    private readonly Transform _thumb;
    private readonly float _barX;
    private readonly float _barTop;
    private readonly float _barHeight;

    private float _scroll;
    private float _target;
    private bool _pressed;
    private bool _onBar;
    private Vector2 _pressPoint;
    private float _pressScroll;
    private float _dragged;
    private float _releasedAt;
    private float _speed;

    private ScrollList(CustomPhoneMenu menu, List<ShapeshifterPanel> panels)
    {
        _menu = menu;
        foreach (var panel in panels)
        {
            _cases.Add((panel, panel.transform.localPosition));
            // Le clic part au relâchement : on sait alors si l'appui a fait défiler la liste.
            if (panel.Button == null) continue;

            panel.Button.OnDown = false;
            panel.Button.OnRepeat = false;
            panel.Button.OnUp = true;
        }

        _rowHeight = _cases[0].Place.y - _cases[ScrollListRules.Columns].Place.y;

        // Barre : juste à droite de la dernière colonne, de la première à la dernière rangée visible.
        var root = menu.transform;
        Vector2 top = root.InverseTransformPoint(panels[ScrollListRules.Columns - 1].Background.bounds.max);
        Vector2 bottom = root.InverseTransformPoint(panels[(ScrollListRules.VisibleRows * ScrollListRules.Columns) - 1].Background.bounds.min);
        _barX = top.x + 0.06f;
        _barTop = top.y;
        _barHeight = top.y - bottom.y;
        var track = MakeBar("ProjetMogusScrollTrack", new Color(0f, 0f, 0f, 0.35f), panels[0], -1.1f);
        track.localPosition = new Vector3(_barX, _barTop - (_barHeight / 2f), track.localPosition.z);
        track.localScale = new Vector3(BarWidth, _barHeight, 1f);
        _thumb = MakeBar("ProjetMogusScrollThumb", new Color(0.9f, 0.92f, 0.95f, 1f), panels[0], -1.2f);
    }

    /// <summary>À appeler avant de préparer les cases d'une nouvelle fenêtre.</summary>
    public static void Reset() => _current = null;

    /// <summary>Fait défiler les cases de cette fenêtre, si elles ne tiennent pas toutes.</summary>
    public static void Attach(CustomPhoneMenu menu)
    {
        try
        {
            var panels = menu.EntryPanels;
            if (ScrollListRules.MaxScroll(panels.Count) == 0) return;

            var list = new ScrollList(menu, panels);
            list.Place();
            _current = list;
            Coroutines.Start(list.CoRun());
            ProjetMogusPlugin.Logger.LogInfo(
                $"Fenêtre de choix : {panels.Count} cases sur {ScrollListRules.Rows(panels.Count)} rangées, liste défilante (rangée de {list._rowHeight:0.00}, barre en {list._barX:0.00}).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Fenêtre de choix : défilement non posé, les cases au-delà de 15 sont hors de portée : {exception}");
        }
    }

    /// <summary>Vrai si ce clic sur la case choisit vraiment ; faux si c'était un défilement.</summary>
    public static bool AcceptsClick(int index)
    {
        var list = _current;
        if (list == null) return true;

        // Un glissement très bref peut finir avant d'avoir été suivi : on regarde aussi où en est le pointeur.
        var dragged = Mathf.Max(list._dragged, list._pressed ? Mathf.Abs(list.Pointer().y - list._pressPoint.y) / list._rowHeight : 0f);
        var outside = ScrollListRules.Outside(index, list._scroll);
        if (ScrollListRules.AcceptsClick(outside, dragged)) return true;

        ProjetMogusPlugin.Logger.LogInfo($"Fenêtre de choix : clic ignoré sur la case {index + 1}, c'était un défilement (glissé de {dragged:0.00} rangée, case sortie de {outside:0.00}).");
        return false;
    }

    private IEnumerator CoRun()
    {
        while (_menu.Component != null)
        {
            try
            {
                Step();
            }
            catch (Exception exception)
            {
                ProjetMogusPlugin.Logger.LogError($"Fenêtre de choix : défilement arrêté : {exception}");
                break;
            }

            yield return null;
        }

        if (_current == this) _current = null;
    }

    private void Step()
    {
        var count = _cases.Count;
        var before = _scroll;
        if (Input.GetMouseButtonDown(0))
        {
            _pressed = true;
            _pressPoint = Pointer();
            _pressScroll = _scroll;
            _speed = 0f;
            _onBar = _pressPoint.x > _barX - 0.04f && _pressPoint.x < _barX + 0.25f;
            // Appuyer pour arrêter une liste qui glisse encore n'est pas choisir la case qui passe dessous.
            _dragged = _onBar ? 1f : Mathf.Abs(_target - _scroll);
        }

        if (_pressed && Input.GetMouseButton(0))
        {
            var point = Pointer();
            var moved = (point.y - _pressPoint.y) / _rowHeight;
            _dragged = Mathf.Max(_dragged, Mathf.Abs(moved));
            if (_onBar) _scroll = ScrollListRules.ScrollAt((_barTop - point.y) / _barHeight, count);
            else if (_dragged >= ScrollListRules.DragThreshold) _scroll = ScrollListRules.Clamp(_pressScroll + moved, count);

            if (Time.deltaTime > 0f) _speed = Mathf.Lerp(_speed, (_scroll - before) / Time.deltaTime, 0.4f);
            _target = _scroll;
        }
        else
        {
            if (_pressed)
            {
                _pressed = false;
                _releasedAt = Time.time;
                _target = ScrollListRules.Settle(_scroll, _onBar ? 0f : _speed, count);
            }

            // Le glissement reste compté un instant après le relâchement, au cas où le jeu traite le clic plus tard.
            if (_dragged > 0f && Time.time - _releasedAt > 0.2f) _dragged = 0f;

            // Un cran de molette : une rangée.
            var wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f) _target = ScrollListRules.Settle(_target - Mathf.Sign(wheel), 0f, count);

            _scroll = Mathf.Abs(_target - _scroll) < 0.005f ? _target : Mathf.Lerp(_scroll, _target, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        if (_scroll != before) Place();
    }

    // Met chaque case et la barre à leur place pour le défilement actuel.
    private void Place()
    {
        for (var index = 0; index < _cases.Count; index++)
        {
            var (panel, place) = _cases[index];
            if (panel == null) continue;

            var opacity = ScrollListRules.Opacity(ScrollListRules.Outside(index, _scroll));
            panel.transform.localPosition = new Vector3(opacity > 0f ? place.x : place.x + Away, place.y + (_scroll * _rowHeight), place.z);
            SetOpacity(panel, opacity);
        }

        var (size, top) = ScrollListRules.Thumb(_scroll, _cases.Count);
        _thumb.localScale = new Vector3(BarWidth, size * _barHeight, 1f);
        _thumb.localPosition = new Vector3(_barX, _barTop - ((top + (size / 2f)) * _barHeight), _thumb.localPosition.z);
    }

    private static void SetOpacity(ShapeshifterPanel panel, float opacity)
    {
        if (panel.Background != null)
        {
            var color = panel.Background.color;
            panel.Background.color = new Color(color.r, color.g, color.b, opacity);
        }

        if (panel.NameText != null) panel.NameText.alpha = opacity;
    }

    // Place de la souris ou du doigt dans la fenêtre.
    private Vector2 Pointer()
    {
        var hud = HudManager.Instance;
        var camera = hud != null && hud.UICamera != null ? hud.UICamera : Camera.main;
        return _menu.transform.InverseTransformPoint(camera!.ScreenToWorldPoint(Input.mousePosition));
    }

    private Transform MakeBar(string name, Color color, ShapeshifterPanel model, float depth)
    {
        if (_white == null)
        {
            _white = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            _white.hideFlags = HideFlags.HideAndDontSave;
        }

        var bar = new GameObject(name) { layer = model.gameObject.layer };
        bar.transform.SetParent(_menu.transform, false);
        bar.transform.localPosition = new Vector3(0f, 0f, depth);
        var renderer = bar.AddComponent<SpriteRenderer>();
        renderer.sprite = _white;
        renderer.color = color;
        renderer.sortingLayerID = model.Background.sortingLayerID;
        renderer.sortingOrder = model.Background.sortingOrder;
        return bar.transform;
    }
}
