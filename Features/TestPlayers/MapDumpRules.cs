using System.Text;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Nom du fichier du relevé de carte (voir MapDump) : « ProjetMogus-carte-&lt;carte&gt;.txt »,
/// avec le nom de la carte d'après le jeu (MapNames), sinon le nom de l'objet de la carte.
/// Seuls lettres, chiffres, tirets et soulignés sont gardés, pour un nom valable partout
/// (Windows comme Android). Logique pure, sans dépendance au jeu : testée par tests/ProjetMogus.Tests.
/// </summary>
public static class MapDumpRules
{
    public const string Prefix = "ProjetMogus-carte-";

    public static string FileName(string? mapName, string? shipName)
    {
        var name = Clean(mapName);
        if (name.Length == 0) name = Clean(shipName);
        if (name.Length == 0) name = "inconnue";
        return Prefix + name + ".txt";
    }

    private static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var clean = new StringBuilder();
        foreach (var c in text.Trim())
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_') clean.Append(c);
            else if (c == ' ' || c == '.' || c == '(' || c == ')') clean.Append('_');
        }

        // Un nom fait seulement de remplacements ne dit rien.
        return clean.ToString().Trim('_');
    }
}
