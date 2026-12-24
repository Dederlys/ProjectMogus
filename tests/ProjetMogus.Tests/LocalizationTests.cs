using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ProjetMogus.Tests;

/// <summary>
/// Cohérence des textes anglais et français du mod (Resources/Commun/Locale) avec le code : aucune
/// clé oubliée dans une langue, aucune clé utilisée sans texte, aucun texte orphelin.
/// </summary>
public static class LocalizationTests
{
    private const string KeyPrefix = "ProjetMogus.";
    // Noms de ressources embarquées : même début que les clés, mais ce ne sont pas des textes.
    private const string ResourcePrefix = "ProjetMogus.Resources.";

    private static readonly Regex KeyLiteral = new("\"(ProjetMogus\\.[A-Za-z0-9.]+)\"", RegexOptions.Compiled);
    private static readonly Regex Marker = new("%[A-Za-z]+%", RegexOptions.Compiled);

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Traductions : l'anglais et le français ont les mêmes clés", SameKeysInBothLanguages));
        tests.Add(("Traductions : aucun texte vide", NoEmptyText));
        tests.Add(("Traductions : chaque clé utilisée dans le code a un texte", EveryKeyInCodeHasText));
        tests.Add(("Traductions : chaque texte est utilisé dans le code", EveryTextIsUsed));
        tests.Add(("Traductions : mêmes repères %...% dans les deux langues", SameMarkersInBothLanguages));
        tests.Add(("Traductions : pas de crochets, que MiraAPI changerait en balises", NoSquareBrackets));
    }

    private static void SameKeysInBothLanguages()
    {
        var english = Load("en_US");
        var french = Load("fr_FR");

        var missingInFrench = english.Keys.Except(french.Keys).ToList();
        var missingInEnglish = french.Keys.Except(english.Keys).ToList();
        Check.True(missingInFrench.Count == 0, $"Clés absentes de fr_FR.xml : {string.Join(", ", missingInFrench)}");
        Check.True(missingInEnglish.Count == 0, $"Clés absentes de en_US.xml : {string.Join(", ", missingInEnglish)}");
    }

    private static void NoEmptyText()
    {
        foreach (var language in new[] { "en_US", "fr_FR" })
        {
            var empty = Load(language).Where(pair => string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key).ToList();
            Check.True(empty.Count == 0, $"Textes vides dans {language}.xml : {string.Join(", ", empty)}");
        }
    }

    private static void EveryKeyInCodeHasText()
    {
        var english = Load("en_US");
        var missing = KeysInCode().Where(key => !english.ContainsKey(key)).ToList();
        Check.True(missing.Count == 0, $"Clés utilisées dans le code sans texte dans en_US.xml : {string.Join(", ", missing)}");
    }

    private static void EveryTextIsUsed()
    {
        var used = KeysInCode();
        var unused = Load("en_US").Keys.Where(key => !used.Contains(key)).ToList();
        Check.True(unused.Count == 0, $"Textes de en_US.xml que le code n'utilise pas : {string.Join(", ", unused)}");
    }

    private static void SameMarkersInBothLanguages()
    {
        var english = Load("en_US");
        var french = Load("fr_FR");
        foreach (var (key, text) in english)
        {
            if (!french.TryGetValue(key, out var translated)) continue;
            Check.Equal(Markers(text), Markers(translated), $"Repères de « {key} »");
        }
    }

    private static void NoSquareBrackets()
    {
        foreach (var language in new[] { "en_US", "fr_FR" })
        {
            var bracketed = Load(language).Where(pair => pair.Value.Contains('[') || pair.Value.Contains(']')).Select(pair => pair.Key).ToList();
            Check.True(bracketed.Count == 0, $"Crochets dans {language}.xml : {string.Join(", ", bracketed)}");
        }
    }

    private static string Markers(string text) =>
        string.Join(" ", Marker.Matches(text).Select(match => match.Value).OrderBy(value => value, StringComparer.Ordinal));

    /// <summary>Textes d'une langue, lus comme le fait MiraAPI : éléments « string » avec un attribut « name ».</summary>
    private static Dictionary<string, string> Load(string language)
    {
        var path = Path.Combine(ProjectRoot(), "Resources", "Commun", "Locale", language + ".xml");
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var element in XDocument.Load(path).Descendants("string"))
        {
            var name = element.Attribute("name")?.Value;
            Check.True(!string.IsNullOrEmpty(name), $"{language}.xml : un texte n'a pas de nom.");
            Check.True(!texts.ContainsKey(name!), $"{language}.xml : la clé {name} est en double.");
            texts[name!] = element.Value;
        }

        Check.True(texts.Count > 0, $"{language}.xml ne contient aucun texte.");
        return texts;
    }

    /// <summary>Clés écrites dans le code du mod (hors tests et fichiers générés par la compilation).</summary>
    private static HashSet<string> KeysInCode()
    {
        var root = ProjectRoot();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            // « .claude/ » : copies de travail du dépôt (worktrees), qui compteraient tout en double.
            if (relative.StartsWith("tests/") || relative.StartsWith("obj/") || relative.StartsWith("bin/") || relative.StartsWith(".claude/")) continue;

            foreach (Match match in KeyLiteral.Matches(File.ReadAllText(file)))
            {
                var key = match.Groups[1].Value;
                if (key.StartsWith(KeyPrefix, StringComparison.Ordinal) && !key.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                {
                    keys.Add(key);
                }
            }
        }

        Check.True(keys.Count > 0, "Aucune clé de traduction trouvée dans le code : la recherche est à revoir.");
        return keys;
    }

    /// <summary>Dossier du mod : le premier, en remontant, qui contient ProjetMogus.csproj.</summary>
    private static string ProjectRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ProjetMogus.csproj"))) return directory.FullName;
        }

        throw new InvalidOperationException("Dossier du mod introuvable à partir du dossier des tests.");
    }
}
