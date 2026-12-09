using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProjetMogus.Features.ModifierMenu;

/// <summary>
/// Décisions de l'onglet Modificateurs (<see cref="ModifierTab"/>), sans rien du jeu : ce qui va
/// sur la ligne ou derrière la roue, valeur suivante des boutons − et +, ordre et place des lignes.
/// </summary>
public static class ModifierTabRules
{
    // Noms des propriétés des classes d'options, les mêmes pour tous les modificateurs du mod.
    public const string ChanceKey = "Chance";
    public const string AmountKey = "Amount";

    /// <summary>Nombre affiché pour un modificateur sans réglage de nombre (aucun aujourd'hui).</summary>
    public const int FixedCount = 1;

    // Place de la liste : première ligne des autres onglets de réglages, puis écarts de l'onglet Rôles.
    public const float Top = 2.1f;
    public const float ListHeaderStep = 0.422f;
    public const float ListRowStep = 0.43f;

    // Place de la page d'un modificateur : écarts des autres onglets de réglages.
    public const float PageHeaderStep = 0.58f;
    public const float PageRowStep = 0.45f;

    /// <summary>MiraAPI laisse défiler jusqu'à « −(fin de la liste) − cette marge ».</summary>
    public const float ScrollMargin = 1.65f;

    // Course minimale : des bornes égales feraient une division par zéro dans la barre de défilement.
    private const float MinScroll = 0.01f;

    // Écart entre le repère de l'onglet Rôles et celui des réglages, d'après la place que MiraAPI
    // donne au même en-tête dans chacun (−0,44 et −0,903).
    private const float UsualOffset = -0.463f;
    private const float MaxOffset = 2f;

    private const float Tolerance = 0.001f;

    /// <summary>
    /// Vrai si les boutons « Rôles » et « Modificateurs » de la colonne de gauche doivent partager
    /// une rangée. Le panneau a la place de trois rangées de grands boutons ; avec « Presets »,
    /// « Réglages », « Rôles » et « Modificateurs », la quatrième déborde du cadre (vu par
    /// l'utilisateur le 9 décembre 2026). MiraAPI ne passe aux petits boutons que pour un mod
    /// qui a aussi une catégorie personnalisée.
    /// </summary>
    /// <param name="alreadySmall">MiraAPI a déjà mis ses petits boutons.</param>
    public static bool SharesRow(bool settingsShown, bool rolesShown, bool modifiersShown, bool alreadySmall) =>
        settingsShown && rolesShown && modifiersShown && !alreadySmall;

    /// <summary>Vrai si l'option se règle sur la ligne même ; sinon elle est derrière la roue.</summary>
    public static bool IsOnRow(string? key) => key is ChanceKey or AmountKey;

    /// <summary>Une roue seulement s'il reste un réglage à montrer, comme pour un rôle.</summary>
    public static bool HasGear(IEnumerable<string?> visibleKeys) => visibleKeys.Any(key => !IsOnRow(key));

    /// <summary>Lignes par ordre alphabétique du nom affiché.</summary>
    public static List<T> Order<T>(IEnumerable<T> rows, Func<T, string> name) =>
        rows.OrderBy(name, StringComparer.InvariantCultureIgnoreCase).ToList();

    /// <summary>Pas de la chance : moitié moins avec Maj enfoncée, comme dans l'onglet Rôles.</summary>
    public static float ChanceStep(float increment, bool shift) => shift ? increment / 2f : increment;

    /// <summary>
    /// Valeur après un clic sur − ou +. Comme dans l'onglet Rôles, un clic au-delà d'une borne
    /// reprend à l'autre borne.
    /// </summary>
    public static float Next(float value, float min, float max, float step, bool up)
    {
        var next = up ? value + step : value - step;
        if (next > max + Tolerance) return min;
        if (next < min - Tolerance) return max;
        return next;
    }

    public static string CountText(float? count) =>
        (count ?? FixedCount).ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Chance affichée ; rien pour un groupe de réglages sans chance.</summary>
    public static string ChanceText(float? chance) =>
        chance is { } value ? value.ToString("0", CultureInfo.InvariantCulture) + "%" : "";

    /// <summary>Hauteur de la ligne n° <paramref name="index"/> (à partir de 0) ; pour le nombre de lignes, fin de la liste.</summary>
    public static float ListRowY(int index) => Top - ListHeaderStep - (index * ListRowStep);

    /// <summary>Même chose pour les réglages d'une page, sous le bouton de retour et le nom.</summary>
    public static float PageRowY(int index) => Top - (2 * PageHeaderStep) - (index * PageRowStep);

    /// <summary>
    /// Fin à annoncer à MiraAPI, qui en tire la borne basse du défilement. Une liste courte
    /// donnerait une borne basse au-dessus de la borne haute : on garde alors une course infime.
    /// </summary>
    public static float ScrollEnd(float end, float scrollMin) =>
        Math.Min(end, -(scrollMin + MinScroll) - ScrollMargin);

    /// <summary>Côté de la flèche de retour, d'après la hauteur mesurée du bandeau ; borné si la mesure est absurde.</summary>
    public static float BackArrowSize(float headerHeight) =>
        float.IsFinite(headerHeight) ? Math.Clamp(headerHeight * 0.9f, 0.35f, 0.65f) : 0.5f;

    /// <summary>Décalage mesuré entre les deux onglets, ou sa valeur habituelle si la mesure est absurde.</summary>
    public static float Offset(float measured) =>
        float.IsFinite(measured) && Math.Abs(measured) <= MaxOffset ? measured : UsualOffset;

    /// <summary>Rapport d'échelle entre les deux onglets, ou 1 si la mesure est absurde.</summary>
    public static float Scale(float measured) => measured is >= 0.5f and <= 2f ? measured : 1f;
}
