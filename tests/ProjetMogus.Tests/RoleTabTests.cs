using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ProjetMogus.Features.Roles;

namespace ProjetMogus.Tests;

/// <summary>Panneau du rôle en partie : description sur plusieurs lignes, pour tous les rôles et dans les deux langues.</summary>
public static class RoleTabTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Panneau du rôle : lignes coupées entre les mots, ponctuation française gardée avec son mot", Wrap));
        tests.Add(("Panneau du rôle : chaque description tient dans la largeur, en sept lignes au plus", EveryDescriptionFits));
        tests.Add(("Panneau du rôle : chaque rôle utilise le texte sur plusieurs lignes", EveryRoleUsesIt));
    }

    private static void Wrap()
    {
        Check.Equal("un deux\ntrois", LineBreaks.Wrap("un deux trois", 8), "Coupé entre deux mots");
        Check.Equal("un deux", LineBreaks.Wrap("un deux", 7), "Juste la largeur : pas de coupure");
        Check.Equal("il\nmeurt ;\nsinon", LineBreaks.Wrap("il meurt ; sinon", 8), "Le point-virgule reste avec son mot");
        Check.Equal("a\nanticonstitutionnel\nb", LineBreaks.Wrap("a anticonstitutionnel b", 5), "Un mot trop long reste entier");
        Check.Equal("", LineBreaks.Wrap("", 5), "Texte vide");
    }

    private static void EveryDescriptionFits()
    {
        foreach (var language in new[] { "en_US", "fr_FR" })
        {
            var descriptions = XDocument.Load(Path.Combine(Root(), "Resources", "Commun", "Locale", $"{language}.xml")).Descendants("string")
                .Where(text => Regex.IsMatch((string?)text.Attribute("name") ?? "", @"^ProjetMogus\.Role\.\w+\.Tab$")).ToList();
            Check.True(descriptions.Count >= 24, $"{language} : descriptions trouvées ({descriptions.Count})");

            foreach (var description in descriptions)
            {
                var wrapped = LineBreaks.Wrap(description.Value, LineBreaks.RolePanelWidth);
                var lines = wrapped.Split('\n');
                var name = $"{language}, {(string?)description.Attribute("name")}";
                Check.True(lines.All(line => line.Length <= LineBreaks.RolePanelWidth), $"{name} : ligne trop longue");
                Check.True(lines.Length <= 7, $"{name} : {lines.Length} lignes");
                Check.Equal(description.Value, wrapped.Replace('\n', ' '), $"{name} : texte inchangé");
            }
        }
    }

    private static void EveryRoleUsesIt()
    {
        var without = Directory.GetFiles(Path.Combine(Root(), "Features", "Roles"), "*.cs", SearchOption.AllDirectories)
            .Where(file => Regex.IsMatch(File.ReadAllText(file), @"class \w+ : \w+, ICustomRole") && !File.ReadAllText(file).Contains("SetTabText() => RoleTab.Text(this);"))
            .Select(Path.GetFileName).ToList();
        Check.True(without.Count == 0, $"Rôles sans retours à la ligne : {string.Join(", ", without)}");
    }

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "ProjetMogus.csproj"))) folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("Racine du projet introuvable");
    }
}
