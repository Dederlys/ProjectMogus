using System;

namespace ProjetMogus.Features.Roles.Guesser;

/// <summary>
/// Liste qui défile dans la fenêtre du Métamorphe du jeu (3 colonnes, 5 rangées visibles). Le
/// défilement se compte en rangées : 0 en haut. Logique pure, testée hors du jeu.
/// </summary>
public static class ScrollListRules
{
    public const int Columns = 3;
    public const int VisibleRows = 5;

    /// <summary>Glissement, en rangées, à partir duquel un appui est un défilement et plus un clic.</summary>
    public const float DragThreshold = 0.15f;

    // Une rangée qui sort s'efface sur cette distance ; l'écran du téléphone a cette marge en haut et en bas.
    private const float FadeRows = 0.7f;

    public static int Rows(int count) => (Math.Max(0, count) + Columns - 1) / Columns;

    /// <summary>Défilement le plus bas ; 0 si tout tient dans la fenêtre.</summary>
    public static int MaxScroll(int count) => Math.Max(0, Rows(count) - VisibleRows);

    public static float Clamp(float scroll, int count) => Math.Min(Math.Max(0f, scroll), MaxScroll(count));

    /// <summary>Rangée entière où s'arrêter, avec un peu d'élan après un glissement (rangées par seconde).</summary>
    public static float Settle(float scroll, float speed, int count) =>
        Clamp((float)Math.Round(scroll + (speed * 0.15f), MidpointRounding.AwayFromZero), count);

    /// <summary>De combien de rangées la case est sortie de la fenêtre ; 0 si elle est dedans.</summary>
    public static float Outside(int index, float scroll)
    {
        var place = (index / Columns) - scroll;
        return Math.Max(0f, Math.Max(-place, place - (VisibleRows - 1)));
    }

    /// <summary>Opacité de la case : 1 dans la fenêtre, 0 une fois sortie (elle est alors retirée).</summary>
    public static float Opacity(float outside) => Math.Min(1f, Math.Max(0f, 1f - (outside / FadeRows)));

    /// <summary>
    /// Vrai si un clic sur la case compte : elle est bien dans la fenêtre, et l'appui n'a pas fait
    /// défiler la liste. Le clic du Devin tire aussitôt : un glissement ne doit jamais en être un.
    /// </summary>
    public static bool AcceptsClick(float outside, float dragged) => outside < 0.3f && Math.Abs(dragged) < DragThreshold;

    /// <summary>Barre de défilement : part de la hauteur occupée, et place de son haut (0 en haut, 1 - part en bas).</summary>
    public static (float Size, float Top) Thumb(float scroll, int count)
    {
        var rows = Math.Max(VisibleRows, Rows(count));
        return ((float)VisibleRows / rows, Clamp(scroll, count) / rows);
    }

    /// <summary>Défilement quand on tient la barre à cette hauteur (0 en haut, 1 en bas).</summary>
    public static float ScrollAt(float height, int count)
    {
        var rows = Math.Max(VisibleRows, Rows(count));
        return Clamp((height * rows) - (VisibleRows / 2f), count);
    }
}
