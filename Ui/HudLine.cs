using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Ui;

/// <summary>
/// Ligne de texte en bas de l'écran du joueur local, pour un rôle (prime du Chasseur, compte
/// des arrosés du Pyromane). Copie du texte « nom de la salle » du jeu, pour sa police.
/// </summary>
public sealed class HudLine
{
    private readonly string _name;
    private readonly Color _color;
    private readonly float _height;
    private readonly float? _fontScale;
    private TextMeshPro? _text;

    // Ce qui est affiché : le relire sur l'objet du jeu en ferait une copie à chaque image.
    private string? _content;
    // Ce dont le texte affiché a été tiré, s'il vient d'un modèle.
    private string? _template;
    private object? _values;

    /// <param name="height">Hauteur à l'écran ; par défaut un peu au-dessus du nom de la salle.</param>
    /// <param name="fontScale">Taille du texte par rapport au nom de la salle (nul : la même).</param>
    public HudLine(string name, Color color, float height = -1.8f, float? fontScale = null)
    {
        _name = name;
        _color = color;
        _height = height;
        _fontScale = fontScale;
    }

    /// <summary>
    /// Affiche un texte traduit rempli de valeurs. À appeler à chaque image : il n'est reconstruit
    /// que si une valeur ou la langue du jeu change.
    /// </summary>
    /// <param name="key">Clé du texte (<see cref="Localization.TextKeys"/>).</param>
    /// <param name="values">Valeurs montrées ; plusieurs valeurs vont dans un tuple.</param>
    /// <param name="fill">Met les valeurs à la place des repères du texte ; « static » pour ne rien allouer.</param>
    public void Show<T>(string key, T values, Func<string, T, string> fill)
        where T : notnull
    {
        var template = Localization.Texts.Get(key);
        if (_text != null && _content != null && template == _template
            && _values is T shown && EqualityComparer<T>.Default.Equals(shown, values))
        {
            Show(_content);
            return;
        }

        Show(fill(template, values));
        _template = template;
        _values = values;
    }

    /// <summary>Affiche ce texte ; ne fait rien tant que l'interface du jeu n'est pas prête.</summary>
    public void Show(string content)
    {
        if (_text == null)
        {
            var hud = HudManager.Instance;
            if (hud == null || hud.roomTracker == null || hud.roomTracker.text == null) return;

            _text = Object.Instantiate(hud.roomTracker.text, hud.transform);
            _text.gameObject.name = _name;
            // La copie ne doit pas se comporter comme le nom de la salle (glissement, texte réécrit).
            var tracker = _text.GetComponent<RoomTracker>();
            if (tracker != null) Object.DestroyImmediate(tracker);
            _text.transform.localPosition = new Vector3(0f, _height, -20f);
            _text.alignment = TextAlignmentOptions.Center;
            _text.color = _color;
            if (_fontScale is { } scale)
            {
                _text.enableAutoSizing = false;
                _text.fontSize *= scale;
            }

            _content = null;
        }

        if (!_text.gameObject.activeSelf) _text.gameObject.SetActive(true);
        if (_content == content) return;

        _text.text = content;
        _content = content;
        _template = null;
        _values = null;
    }

    /// <summary>Cache la ligne.</summary>
    public void Hide()
    {
        if (_text != null && _text.gameObject.activeSelf) _text.gameObject.SetActive(false);
    }
}
