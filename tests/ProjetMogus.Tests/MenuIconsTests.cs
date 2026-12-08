using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjetMogus.Tests;

/// <summary>Icônes des onglets Rôles et Modificateurs : aucune image absente, aucun rôle ni modificateur oublié.</summary>
public static class MenuIconsTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Icônes du menu : chaque image existe", EveryImageExists));
        tests.Add(("Icônes du menu : chaque rôle a la sienne", EveryRoleHasItsIcon));
        tests.Add(("Icônes du menu : chaque modificateur a la sienne", EveryModifierHasItsIcon));
    }

    private static void EveryImageExists()
    {
        var images = Regex.Matches(Icons(), "= Load\\(\"(\\w+)\"").Select(match => match.Groups[1].Value).ToList();
        Check.True(images.Count > 0, "Aucune image trouvée dans MenuIcons.cs");

        // Nom exact, majuscules comprises : c'est un nom de ressource, pas un chemin Windows.
        var files = Directory.GetFiles(Path.Combine(Root(), "Resources"), "*.png").Select(Path.GetFileNameWithoutExtension).ToHashSet();
        var missing = images.Where(image => !files.Contains(image)).ToList();
        Check.True(missing.Count == 0, $"Images absentes de Resources : {string.Join(", ", missing)}");
        Check.Equal(images.Count, images.Distinct().Count(), "Images différentes");
    }

    private static void EveryRoleHasItsIcon()
    {
        var roles = Sources().Where(source => Regex.IsMatch(source.Text, @"class \w+ : \w+, ICustomRole")).ToList();
        Check.True(roles.Count > 0, "Aucun rôle trouvé");

        var icons = roles.Select(role => (role.Name, Icon: Regex.Match(role.Text, @"Icon = MenuIcons\.(\w+),").Groups[1].Value)).ToList();
        var without = icons.Where(role => role.Icon.Length == 0).Select(role => role.Name).ToList();
        Check.True(without.Count == 0, $"Rôles sans icône : {string.Join(", ", without)}");
        Check.Equal(roles.Count, icons.Select(role => role.Icon).Distinct().Count(), "Icônes différentes");
    }

    private static void EveryModifierHasItsIcon()
    {
        var groups = Sources()
            .SelectMany(source => Regex.Matches(source.Text, @"class (\w+Options) : AbstractOptionGroup<\w+Modifier>"))
            .Select(match => match.Groups[1].Value).Append("LoversOptions").ToList();
        Check.True(groups.Count > 1, "Aucun groupe de réglages de modificateur trouvé");

        var icons = Icons();
        var without = groups.Where(group => !icons.Contains($"{group} =>")).ToList();
        Check.True(without.Count == 0, $"Modificateurs sans icône : {string.Join(", ", without)}");
    }

    private static string Icons() => File.ReadAllText(Path.Combine(Root(), "Features", "Roles", "MenuIcons.cs"));

    private static IEnumerable<(string Name, string Text)> Sources() =>
        Directory.GetFiles(Path.Combine(Root(), "Features", "Roles"), "*.cs", SearchOption.AllDirectories)
            .Select(file => (Path.GetFileName(file), File.ReadAllText(file)));

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "ProjetMogus.csproj"))) folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("Racine du projet introuvable");
    }
}
