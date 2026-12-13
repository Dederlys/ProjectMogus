using System.Collections.Generic;

namespace ProjetMogus.Features.MeetingInfo;

/// <summary>Réglages du joueur (et non de la partie) pour la ligne ajoutée sous les pseudos en réunion.</summary>
/// <param name="RolesWhenDead">Mort : voir le rôle de tous les joueurs.</param>
/// <param name="TasksWhenDead">Mort : voir les tâches faites sur le total, pour les équipiers.</param>
/// <param name="OwnRoleWhenAlive">Vivant : voir un rappel de son propre rôle.</param>
/// <param name="OwnTasksWhenAlive">Vivant : voir ses propres tâches faites sur le total.</param>
public readonly record struct MeetingInfoSettings(bool RolesWhenDead, bool TasksWhenDead, bool OwnRoleWhenAlive, bool OwnTasksWhenAlive);

/// <summary>
/// Ce que la réunion affiche sous le pseudo d'un joueur, selon qui regarde : un joueur mort
/// voit le rôle de tous et l'avancement des tâches des équipiers ; un joueur vivant ne voit
/// qu'un rappel de son propre rôle et de ses propres tâches. Chaque affichage a son réglage,
/// propre au joueur.
/// Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class MeetingInfoRule
{
    /// <summary>Vrai si le rôle de ce joueur s'affiche sous son pseudo.</summary>
    /// <param name="viewerIsDead">Celui qui regarde est mort.</param>
    /// <param name="isViewer">Le joueur affiché est celui qui regarde.</param>
    public static bool ShowsRole(bool viewerIsDead, bool isViewer, MeetingInfoSettings settings) =>
        viewerIsDead ? settings.RolesWhenDead : isViewer && settings.OwnRoleWhenAlive;

    /// <summary>
    /// Vrai si l'avancement des tâches de ce joueur s'affiche : pour un mort qui regarde, celui
    /// de tous ; pour un vivant, le sien seulement. Dans les deux cas, seulement pour un
    /// équipier dont les tâches comptent (ni imposteur, ni Bouffon).
    /// </summary>
    /// <param name="isViewer">Le joueur affiché est celui qui regarde.</param>
    /// <param name="roleTasksCount">Les tâches de ce rôle comptent dans la progression de l'équipage.</param>
    /// <param name="total">Nombre de tâches du joueur ; sans tâche, rien à afficher.</param>
    public static bool ShowsTasks(bool viewerIsDead, bool isViewer, bool isImpostor, bool roleTasksCount, int total, MeetingInfoSettings settings) =>
        (viewerIsDead ? settings.TasksWhenDead : isViewer && settings.OwnTasksWhenAlive)
        && !isImpostor && roleTasksCount && total > 0;

    /// <summary>Tâches faites et nombre total, d'après l'état « terminée » de chaque tâche.</summary>
    public static (int Done, int Total) CountTasks(IEnumerable<bool> completed)
    {
        var done = 0;
        var total = 0;
        foreach (var complete in completed)
        {
            total++;
            if (complete) done++;
        }

        return (done, total);
    }

    /// <summary>Ligne sans mise en forme, pour le journal : « Shérif (3/8) », « Shérif », « (3/8) » ou rien.</summary>
    public static string Plain(string? role, (int Done, int Total)? tasks) =>
        Join(role, tasks is { } value ? Count(value) : null);

    /// <summary>
    /// Couleur du compteur de tâches : jaune, à la demande de l'utilisateur (3 décembre 2026),
    /// pour rester lisible sur toutes les couleurs de fond des zones de vote, blanc compris.
    /// </summary>
    public const string TasksColorHex = "#FAD934";

    /// <summary>Ligne affichée : le nom du rôle dans sa couleur, puis les tâches en jaune.</summary>
    /// <param name="colorHex">Couleur du rôle, au format de <see cref="Hex"/>.</param>
    public static string Rich(string? role, string colorHex, (int Done, int Total)? tasks) =>
        Join(
            string.IsNullOrEmpty(role) ? null : $"<color={colorHex}>{role}</color>",
            tasks is { } value ? $"<color={TasksColorHex}>{Count(value)}</color>" : null);

    /// <summary>Séparateur entre la ligne, la lettre clair/sombre et le nom de couleur du jeu.</summary>
    public const string Separator = " · ";

    /// <summary>
    /// Lettre qui dit si la couleur d'un joueur compte comme claire ou sombre, pour lire les
    /// indices du Médium, du Détective et du journal des portails (demande de l'utilisateur le
    /// 12 décembre 2026 : « aucun moyen de savoir ce qui est considéré light ou dark »). Elle est
    /// entre parenthèses (demande du 13 décembre 2026, après l'avoir vue en jeu) : « (C) ». Rien
    /// si le joueur a coupé le réglage ou si la couleur du joueur est inconnue.
    /// </summary>
    /// <param name="lightLetter">Lettre d'une couleur claire dans la langue du jeu (« L », « C »).</param>
    /// <param name="darkLetter">Lettre d'une couleur sombre (« D », « O »).</param>
    public static string? ToneLetter(bool settingOn, bool colorKnown, bool isLight, string lightLetter, string darkLetter) =>
        settingOn && colorKnown ? $"({(isLight ? lightLetter : darkLetter)})" : null;

    /// <summary>
    /// Plus petite échelle de la ligne : en dessous, elle ne se lit plus ; elle déborde alors de
    /// la case plutôt que de rapetisser encore, et le journal le dit.
    /// </summary>
    public const float MinFitScale = 0.7f;

    /// <summary>
    /// Échelle à donner à la ligne pour qu'elle tienne dans la case de vote : 1 si elle tient,
    /// sinon le rapport entre la place et sa largeur, sans descendre sous
    /// <see cref="MinFitScale"/>. Un rôle au nom long, ses tâches, la lettre clair/sombre et le
    /// nom de couleur de l'aide aux daltoniens peuvent dépasser la case (crainte de l'utilisateur
    /// le 13 décembre 2026). Une mesure nulle ou négative laisse l'échelle à 1.
    /// </summary>
    /// <param name="textWidth">Largeur de la ligne à l'échelle 1.</param>
    /// <param name="availableWidth">Place dans la case, marges retirées.</param>
    public static float FitScale(float textWidth, float availableWidth)
    {
        if (textWidth <= 0f || availableWidth <= 0f || textWidth <= availableWidth) return 1f;

        var scale = availableWidth / textWidth;
        return scale < MinFitScale ? MinFitScale : scale;
    }

    /// <summary>Vrai si la ligne déborde encore de la case une fois réduite à cette échelle.</summary>
    public static bool Overflows(float textWidth, float availableWidth, float scale) =>
        textWidth > 0f && availableWidth > 0f && textWidth * scale > availableWidth * 1.001f;

    /// <summary>La ligne sans ses balises de couleur, pour le journal.</summary>
    public static string StripTags(string rich)
    {
        var plain = new System.Text.StringBuilder(rich.Length);
        var inTag = false;
        foreach (var character in rich)
        {
            if (character == '<') inTag = true;
            else if (character == '>' && inTag) inTag = false;
            else if (!inTag) plain.Append(character);
        }

        return plain.ToString();
    }

    /// <summary>La ligne suivie de la lettre clair/sombre ; la lettre seule si la ligne est vide.</summary>
    public static string WithTone(string line, string? letter)
    {
        if (string.IsNullOrEmpty(letter)) return line;

        return line.Length == 0 ? letter : line + Separator + letter;
    }

    /// <summary>Couleur au format des balises de texte du jeu : « #F8CD46 ».</summary>
    public static string Hex(byte red, byte green, byte blue) => $"#{red:X2}{green:X2}{blue:X2}";

    /// <summary>Pourquoi la réunion affiche ou non quelque chose, en clair, pour le journal.</summary>
    public static string Explain(bool viewerIsDead, MeetingInfoSettings settings) =>
        viewerIsDead
            ? $"joueur mort ; réglages : rôles de tous = {YesNo(settings.RolesWhenDead)}, tâches des équipiers = {YesNo(settings.TasksWhenDead)}"
            : $"joueur vivant ; réglages : rappel de son rôle = {YesNo(settings.OwnRoleWhenAlive)}, de ses tâches = {YesNo(settings.OwnTasksWhenAlive)}";

    private static string Count((int Done, int Total) tasks) => $"({tasks.Done}/{tasks.Total})";

    private static string Join(string? role, string? count)
    {
        if (string.IsNullOrEmpty(role)) return count ?? string.Empty;

        return count == null ? role : $"{role} {count}";
    }

    private static string YesNo(bool value) => value ? "oui" : "non";
}
