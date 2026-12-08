using TMPro;
using UnityEngine;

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

    /// <param name="height">Hauteur à l'écran ; par défaut un peu au-dessus du nom de la salle.</param>
    /// <param name="fontScale">Taille du texte par rapport au nom de la salle (nul : la même).</param>
    public HudLine(string name, Color color, float height = -1.8f, float? fontScale = null)
    {
        _name = name;
        _color = color;
        _height = height;
        _fontScale = fontScale;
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
        }

        if (!_text.gameObject.activeSelf) _text.gameObject.SetActive(true);
        if (_text.text != content) _text.text = content;
    }

    /// <summary>Cache la ligne.</summary>
    public void Hide()
    {
        if (_text != null && _text.gameObject.activeSelf) _text.gameObject.SetActive(false);
    }
}
