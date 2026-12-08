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
    // MiraAPI redemande ce texte à chaque image : la dernière description coupée est gardée.
    private static string? _description;
    private static string _wrapped = string.Empty;

    /// <summary>Texte du panneau pour ce rôle, dans la langue du jeu.</summary>
    public static StringBuilder Text(ICustomRole role)
    {
        var description = role.RoleLongDescription;
        if (description != _description)
        {
            _description = description;
            _wrapped = LineBreaks.Wrap(description, LineBreaks.RolePanelWidth);
        }

        var title = Texts.Format(TextKeys.RoleTabTitle, ("%role%", $"<b>{role.RoleName}</b>"));
        return new StringBuilder()
            .Append($"<color=#{ColorUtility.ToHtmlStringRGB(role.RoleColor)}>{title}</color>\n")
            .Append($"<size=70%>{_wrapped}\n");
    }
}
