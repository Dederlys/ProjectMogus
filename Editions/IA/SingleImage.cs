using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Editions.IA;

/// <summary>Une image seule, teintée d'un bloc : la trace du Ninja de la version IA.</summary>
internal sealed class SingleImage : ITintedView
{
    private readonly SpriteRenderer _renderer;

    public SingleImage(SpriteRenderer renderer) => _renderer = renderer;

    public void SetColor(Color color)
    {
        if (_renderer != null) _renderer.color = color;
    }

    // Rien d'autre que l'image elle-même, qui part avec son objet.
    public void Release()
    {
    }
}
