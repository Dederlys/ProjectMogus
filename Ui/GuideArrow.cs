using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Flèche de bord d'écran qui pointe vers un endroit de la carte, pour le joueur local seul.
/// C'est la flèche du jeu (celle des sabotages) avec l'image de flèche du mod (<see cref="Visuals.Arrow"/>,
/// blanche à bord sombre), teintée à la demande.
/// </summary>
public sealed class GuideArrow
{
    private readonly string _name;
    private readonly Color _color;
    private GameObject? _arrow;
    private ArrowBehaviour? _behaviour;
    private SpriteRenderer? _renderer;
    private bool _hasImage;

    public GuideArrow(string name, Color color)
    {
        _name = name;
        _color = color;
    }

    /// <summary>Vrai si la flèche est affichée.</summary>
    public bool Shown => _arrow != null && _arrow.activeSelf;

    /// <summary>Affiche la flèche et la fait pointer vers ce point.</summary>
    public void PointAt(Vector3 target)
    {
        if (_arrow == null || _behaviour == null)
        {
            // Couche de l'interface, comme les flèches du jeu.
            _arrow = new GameObject(_name) { layer = 5 };
            _renderer = _arrow.AddComponent<SpriteRenderer>();
            _renderer.color = _color;
            _behaviour = _arrow.AddComponent<ArrowBehaviour>();
            _behaviour.image = _renderer;
            _hasImage = false;
        }

        // L'image peut ne pas être prête à la création de la flèche : redemandée tant qu'elle manque.
        if (!_hasImage && _renderer != null)
        {
            var image = Visuals.Arrow();
            if (image != null)
            {
                _renderer.sprite = image;
                _hasImage = true;
            }
        }

        _behaviour.target = target;
        if (!_arrow.activeSelf) _arrow.SetActive(true);
    }

    /// <summary>Cache la flèche.</summary>
    public void Hide()
    {
        if (_arrow != null && _arrow.activeSelf) _arrow.SetActive(false);
    }
}
