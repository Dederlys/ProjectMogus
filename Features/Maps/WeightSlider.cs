using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using ProjetMogus.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace ProjetMogus.Features.Maps;

/// <summary>
/// Curseur des lignes « Chances : carte » : il remplace la case de valeur entre les boutons
/// − et + (qui restent là pour l'ajustement fin), et le pourcentage passe à droite.
/// Il s'appuie sur le SlideBar du jeu pour capter la souris ou le doigt ; le calcul de la
/// valeur est fait ici.
/// </summary>
public static class WeightSlider
{
    public const string ObjectName = "ProjetMogusCurseur";

    private const string FillName = "Remplissage";
    private const string HandleName = "Poignee";
    private const string ValueBoxName = "ValueBox";

    // Dimensions dans le repère de la ligne d'option.
    private const float TrackThickness = 0.2f;
    private const float FillThickness = 0.12f;
    private const float HandleDiameter = 0.44f;
    // Espace laissé entre la barre et le centre des boutons − et +.
    private const float ButtonsMargin = 0.8f;
    // Hauteur de la zone qui capte le clic, plus haute que la barre pour être facile à saisir.
    private const float GrabHeight = 0.55f;
    // Écart entre le bouton + et le pourcentage affiché à sa droite.
    private const float ValueTextGap = 0.4f;
    // Devant le fond de la ligne (z plus petit = plus près de la caméra).
    private const float DepthInRow = -2f;

    private static readonly Color TrackInside = new(0.07f, 0.09f, 0.1f, 0.9f);
    private static readonly Color TrackOutline = new(1f, 1f, 1f, 0.9f);
    private static readonly Color FillColor = new(0.3f, 0.8f, 0.7f, 1f);
    private static readonly Color HandleOutline = new(0.12f, 0.14f, 0.16f, 1f);

    private static Sprite? _trackSprite;
    private static Sprite? _fillSprite;
    private static Sprite? _handleSprite;

    public static void Attach(ModdedNumberOption modded, NumberOption row)
    {
        var minus = row.MinusBtn.transform.localPosition;
        var plus = row.PlusBtn.transform.localPosition;
        // La barre occupe la place de la case de valeur, entre les deux boutons.
        var length = plus.x - minus.x - ButtonsMargin;
        var center = new Vector3((minus.x + plus.x) / 2f, minus.y, DepthInRow);

        // Inactif pendant le montage : le SlideBar du jeu lit ses références dès son activation.
        var root = new GameObject(ObjectName);
        root.SetActive(false);
        root.layer = row.gameObject.layer;
        root.transform.SetParent(row.transform, false);
        root.transform.localPosition = center;

        // Même matériau que la ligne : il porte le masque qui coupe ce qui dépasse de la liste.
        var material = row.LabelBackground != null ? row.LabelBackground.material : null;

        _trackSprite ??= ShapeSprites.CreatePill(32, TrackThickness, TrackInside, TrackOutline, 3f);
        _fillSprite ??= ShapeSprites.CreatePill(32, FillThickness, FillColor, FillColor, 0f);
        _handleSprite ??= ShapeSprites.CreatePill(64, HandleDiameter, Color.white, HandleOutline, 6f);

        var track = NewSprite("Barre", root, _trackSprite, material, 0f);
        track.drawMode = SpriteDrawMode.Sliced;
        track.size = new Vector2(length, TrackThickness);

        var fill = NewSprite(FillName, root, _fillSprite, material, -0.01f);
        fill.drawMode = SpriteDrawMode.Sliced;

        var handle = NewSprite(HandleName, root, _handleSprite, material, -0.02f);

        var collider = root.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(length + HandleDiameter, GrabHeight);

        var slider = root.AddComponent<SlideBar>();
        // Le jeu repeint Bar et Dot en blanc ou en gris selon l'état : on lui donne la poignée
        // pour les deux, la barre et son remplissage gardent ainsi leurs couleurs.
        slider.Bar = handle;
        slider.Dot = handle;
        slider.Vertical = false;
        // Course de la poignée : son centre s'arrête au centre des bouts arrondis de la barre.
        slider.Range = new FloatRange(-length / 2f + TrackThickness / 2f, length / 2f - TrackThickness / 2f);
        slider.Colliders = new Il2CppReferenceArray<Collider2D>(new Collider2D[] { collider });
        // Un composant ajouté par le code n'a pas ses événements : le jeu les appelle sans
        // vérifier, et une référence vide ici bloque tous les clics du menu.
        slider.OnValueChange = new UnityEvent();
        slider.OnMouseOver = new UnityEvent();
        slider.OnMouseOut = new UnityEvent();

        var valueBox = row.transform.Find(ValueBoxName);
        if (valueBox != null) valueBox.gameObject.SetActive(false);

        // Le pourcentage passe à droite du bouton +, aligné à gauche.
        var valueText = row.ValueText;
        if (valueText != null)
        {
            var zone = valueText.rectTransform.sizeDelta.x;
            var left = plus.x + ValueTextGap;
            var position = valueText.transform.localPosition;
            valueText.transform.localPosition = new Vector3(left + zone / 2f, position.y, position.z);
            valueText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        root.SetActive(true);
        Sync(modded, row);
    }

    /// <summary>Place la poignée et le remplissage selon la valeur de l'option.</summary>
    public static void Sync(ModdedNumberOption modded, OptionBehaviour row)
    {
        var root = row.transform.Find(ObjectName);
        if (root == null) return;

        var slider = root.GetComponent<SlideBar>();
        var handle = root.Find(HandleName);
        var fill = root.Find(FillName);
        if (slider == null || handle == null || fill == null) return;

        var min = slider.Range.min;
        var max = slider.Range.max;
        var t = Mathf.InverseLerp(modded.Min, modded.Max, modded.Value);
        var x = Mathf.Lerp(min, max, t);

        slider.Value = t;
        handle.localPosition = new Vector3(x, 0f, handle.localPosition.z);

        // Le remplissage va du bout gauche de la barre jusqu'au centre de la poignée.
        var start = min - FillThickness / 2f;
        var width = x - start;
        var fillRenderer = fill.GetComponent<SpriteRenderer>();
        fillRenderer.enabled = t > 0f;
        fillRenderer.size = new Vector2(Mathf.Max(width, FillThickness), FillThickness);
        fill.localPosition = new Vector3(start + Mathf.Max(width, FillThickness) / 2f, 0f, fill.localPosition.z);
    }

    /// <summary>
    /// Appelé pendant un glissement sur un SlideBar. Retourne faux si ce n'est pas l'un des
    /// nôtres (le jeu le traite alors lui-même).
    /// </summary>
    public static bool HandleDrag(SlideBar slider)
    {
        if (slider.gameObject.name != ObjectName) return false;

        try
        {
            var row = slider.transform.parent.GetComponent<NumberOption>();
            var component = row != null ? row.GetComponent<MiraNumberOptionComponent>() : null;
            var modded = component != null ? component.NumberOption : null;
            if (row == null || modded == null) return true;

            // Position du pointeur ramenée dans le repère du curseur : indépendant de l'échelle du menu.
            Vector2 pointer = PassiveButtonManager.Instance.controller.DragPosition;
            var local = slider.transform.InverseTransformPoint(
                new Vector3(pointer.x, pointer.y, slider.transform.position.z));
            var t = Mathf.InverseLerp(slider.Range.min, slider.Range.max, local.x);

            var steps = MathF.Round(t * (modded.Max - modded.Min) / modded.Increment);
            var value = Mathf.Clamp(modded.Min + steps * modded.Increment, modded.Min, modded.Max);
            if (Mathf.Approximately(value, row.Value)) return true;

            // Même séquence que les boutons + et − de MiraAPI.
            row.Value = value;
            row.OnValueChanged.Invoke(row);
            row.AdjustButtonsActiveState();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Curseur de chances : {exception}");
        }

        return true;
    }

    private static SpriteRenderer NewSprite(string name, GameObject parent, Sprite sprite, Material? material, float z)
    {
        var child = new GameObject(name);
        child.layer = parent.layer;
        child.transform.SetParent(parent.transform, false);
        child.transform.localPosition = new Vector3(0f, 0f, z);

        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (material != null) renderer.material = material;
        return renderer;
    }
}
