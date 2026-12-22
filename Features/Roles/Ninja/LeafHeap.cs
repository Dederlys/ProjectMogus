using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Roles.Ninja;

/// <summary>
/// Trace du Ninja, à l'écran : le tas de feuilles de <see cref="LeafHeapRules"/>, fait de deux
/// images de feuille répétées, avec son ombre. Le même dans les deux versions du mod (choix de
/// l'utilisateur, 22 décembre 2026, après l'avoir vu en jeu : il le préfère à l'ancienne image).
/// </summary>
/// <remarks>
/// Une centaine d'images par tas, mais une seule couleur à changer à chaque image du jeu : toutes
/// partagent une matière propre au tas, et c'est elle qui porte la teinte de la trace. Chaque
/// feuille garde sa clarté à elle (le relief), fixée une fois.
/// </remarks>
internal sealed class LeafHeap
{
    // Écart de profondeur entre deux feuilles : les plus proches passent devant, et le tas entier
    // reste derrière les joueurs (la trace est posée 0,01 derrière eux).
    private const float DepthStep = 0.00001f;
    private const float ShadowBehind = 0.0005f;
    private const int ShadowPixels = 64;

    private static Sprite? _shadow;

    private readonly Material? _material;

    private LeafHeap(Material? material) => _material = material;

    /// <summary>Pose le tas sous cet objet, déjà placé à l'endroit de la trace.</summary>
    /// <param name="x">Position de la trace sur la carte : c'est d'elle que le tas est tiré.</param>
    /// <param name="y">Position de la trace sur la carte.</param>
    /// <param name="sentFromHere">Vrai chez le joueur qui a envoyé la trace.</param>
    /// <param name="leaves">Les deux images de feuille, taillées en unités du dessin.</param>
    public static LeafHeap Add(GameObject trace, float x, float y, bool sentFromHere, Sprite[] leaves)
    {
        var seed = LeafHeapRules.Seed(x, y, sentFromHere);
        var kind = LeafHeapRules.Kind(seed);
        var layout = LeafHeapRules.Layout(kind, seed);

        // Tout ce qui suit est en unités du dessin : cet objet les ramène aux unités du jeu.
        var heap = new GameObject("Tas") { layer = trace.layer };
        heap.transform.SetParent(trace.transform, false);
        var toWorld = 1f / LeafHeapRules.DrawingUnitsPerWorldUnit;
        heap.transform.localScale = new Vector3(toWorld, toWorld, 1f);

        var shadow = new GameObject("Ombre") { layer = trace.layer };
        shadow.transform.SetParent(heap.transform, false);
        shadow.transform.localPosition = new Vector3(0f, -LeafHeapRules.ShadowDrop, ShadowBehind);
        var diameter = 2f * LeafHeapRules.ShadowRadius;
        shadow.transform.localScale = new Vector3(diameter, diameter * LeafHeapRules.RingSquash, 1f);
        var shadowRenderer = shadow.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = ShadowSprite();

        // La matière du tas : celle des images ordinaires, en un exemplaire à lui.
        var shared = shadowRenderer.sharedMaterial;
        var material = shared != null ? new Material(shared) { hideFlags = HideFlags.HideAndDontSave } : null;
        if (material != null) shadowRenderer.sharedMaterial = material;

        // Les feuilles sont écrasées en hauteur après avoir tourné : l'écrasement est porté par leur
        // parent, et leur hauteur dans ce parent est divisée d'autant pour retomber au bon endroit.
        var squashed = new GameObject("Feuilles") { layer = trace.layer };
        squashed.transform.SetParent(heap.transform, false);
        squashed.transform.localScale = new Vector3(1f, LeafHeapRules.LeafSquash, 1f);

        for (var index = 0; index < layout.Count; index++)
        {
            var leaf = layout[index];
            var item = new GameObject("Feuille") { layer = trace.layer };
            item.transform.SetParent(squashed.transform, false);
            item.transform.localPosition = new Vector3(leaf.X, (leaf.Y + leaf.Lift) / LeafHeapRules.LeafSquash, -index * DepthStep);
            item.transform.localRotation = Quaternion.Euler(0f, 0f, leaf.Angle);
            item.transform.localScale = new Vector3(leaf.Scale, leaf.Scale, 1f);

            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = leaves[leaf.Image % leaves.Length];
            renderer.color = new Color(leaf.Shade, leaf.Shade, leaf.Shade, 1f);
            if (material != null) renderer.sharedMaterial = material;
        }

        ProjetMogusPlugin.Logger.LogInfo(
            $"Ninja : trace en tas de feuilles, disposition {(kind == LeafHeapKind.Ring ? "B (bourrelet)" : "D (bourrelet soufflé)")}, " +
            $"{layout.Count} feuilles, tirée de la position de la trace (graine {seed}, position {(sentFromHere ? "envoyée d'ici" : "reçue du réseau")}) : " +
            "le même tas chez tous les joueurs." +
            (material == null ? " Matière des images introuvable : le tas ne prendra pas la couleur de la trace." : string.Empty));
        return new LeafHeap(material);
    }

    /// <summary>Applique la couleur de la trace (opacité comprise) à tout le tas.</summary>
    public void SetColor(Color color)
    {
        if (_material == null) return;

        var (red, green, blue) = LeafHeapRules.Tint(color.r, color.g, color.b);
        _material.color = new Color(red, green, blue, color.a);
    }

    /// <summary>Rend la matière du tas. À appeler quand la trace est retirée, par celui qui la retire.</summary>
    public void Release()
    {
        if (_material != null) Object.Destroy(_material);
    }

    // Disque sombre, plein au centre et fondu vers le bord, dessiné une fois par le code ; il est
    // étiré en ellipse par l'objet qui le porte. Noir : la teinte de la trace ne change que son opacité.
    private static Sprite ShadowSprite()
    {
        if (_shadow != null) return _shadow;

        var texture = new Texture2D(ShadowPixels, ShadowPixels, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var points = new Color32[ShadowPixels * ShadowPixels];
        var radius = ShadowPixels / 2f;
        for (var y = 0; y < ShadowPixels; y++)
        {
            for (var x = 0; x < ShadowPixels; x++)
            {
                var dx = (x + 0.5f - radius) / radius;
                var dy = (y + 0.5f - radius) / radius;
                var distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                var fade = Mathf.Clamp01((1f - distance) / (1f - LeafHeapRules.ShadowCore));
                points[(y * ShadowPixels) + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(255f * LeafHeapRules.ShadowAlpha * fade));
            }
        }

        texture.SetPixels32(points);
        texture.Apply(false, true);

        // Un point de large par unité : l'échelle de l'objet donne directement son diamètre.
        _shadow = Sprite.Create(
            texture, new Rect(0f, 0f, ShadowPixels, ShadowPixels), new Vector2(0.5f, 0.5f), ShadowPixels, 0, SpriteMeshType.FullRect);
        _shadow.name = "ProjetMogusOmbreFeuilles";
        _shadow.hideFlags = HideFlags.HideAndDontSave;
        return _shadow;
    }
}
