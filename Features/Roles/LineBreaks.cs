using System.Text;

namespace ProjetMogus.Features.Roles;

/// <summary>
/// Retours à la ligne d'un texte long, entre les mots. Logique pure, sans dépendance au jeu :
/// testée par tests/ProjetMogus.Tests.
/// </summary>
public static class LineBreaks
{
    /// <summary>
    /// Largeur du panneau du rôle, en caractères : à peu près celle du panneau des tâches, mesurée
    /// sur une capture de l'utilisateur (8 décembre 2026).
    /// </summary>
    public const int RolePanelWidth = 46;

    /// <summary>Coupe le texte en lignes d'au plus <paramref name="width"/> caractères ; un mot plus long reste entier.</summary>
    public static string Wrap(string text, int width)
    {
        var result = new StringBuilder(text.Length + 8);
        var words = text.Split(' ');
        var length = 0;
        for (var i = 0; i < words.Length; i++)
        {
            // En français, « ; » ou « : » suit une espace : il reste sur la ligne du mot qui le précède.
            var word = words[i];
            while (i + 1 < words.Length && IsPunctuation(words[i + 1])) word += " " + words[++i];

            if (length > 0 && length + 1 + word.Length > width)
            {
                result.Append('\n');
                length = 0;
            }
            else if (length > 0)
            {
                result.Append(' ');
                length++;
            }

            result.Append(word);
            length += word.Length;
        }

        return result.ToString();
    }

    private static bool IsPunctuation(string word) => word is ";" or ":" or "!" or "?" or "»";
}
