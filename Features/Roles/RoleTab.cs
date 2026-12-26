using System.Text;
using MiraAPI.Roles;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Texte du panneau du rôle, sous celui des tâches : nom du rôle, puis sa description sur plusieurs
/// lignes. Chaque rôle du mod l'utilise dans <c>SetTabText</c>.
/// </summary>
/// <remarks>
/// De lui-même, MiraAPI écrit la description sur une seule ligne, qui sortait de l'écran (capture de
/// l'utilisateur, 8 décembre 2026), et « Your role is » en anglais dans toutes les langues.
/// </remarks>
public static class RoleTab
{
    // MiraAPI redemande ce texte à chaque image (CustomRoleManager.UpdateRoleTab) et ne fait que
    // le lire (ToString) : le dernier texte fini est gardé et rendu tel quel, tant que le nom du
    // rôle, sa couleur et sa description n'ont pas changé. Refait à chaque image, il coûtait un
    // titre, deux textes composés et un StringBuilder par image, pour tous les rôles.
    // La langue n'est pas relue à part : la description change avec elle, et le titre avec.
    private static string? _name;
    private static string? _description;
    private static Color _color;
    private static StringBuilder? _text;

    /// <summary>
    /// Texte du panneau pour ce rôle, dans la langue du jeu. À lire seulement : c'est le même
    /// objet d'un appel à l'autre.
    /// </summary>
    public static StringBuilder Text(ICustomRole role)
    {
        var name = role.RoleName;
        var description = role.RoleLongDescription;
        var color = role.RoleColor;
        // Couleur comparée par ses composantes : l'opérateur d'Unity passerait par le jeu.
        if (_text != null && name == _name && description == _description
            && color.r == _color.r && color.g == _color.g && color.b == _color.b)
        {
            return _text;
        }

        _name = name;
        _description = description;
        _color = color;

        var title = Texts.Format(TextKeys.RoleTabTitle, ("%role%", $"<b>{name}</b>"));
        _text = new StringBuilder()
            .Append($"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{title}</color>\n")
            .Append($"<size=70%>{LineBreaks.Wrap(description, LineBreaks.RolePanelWidth)}\n");
        return _text;
    }
}
