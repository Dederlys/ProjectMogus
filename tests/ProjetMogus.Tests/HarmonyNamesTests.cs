using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjetMogus.Tests;

/// <summary>
/// Noms que Harmony réserve dans une classe de patchs. Au chargement du mod, il appelle lui-même
/// toute méthode nommée « Prepare » ou « Cleanup » d'une classe marquée [HarmonyPatch] ; une
/// erreur dedans arrête le chargement du mod entier. Vu le 23 décembre 2026 : une méthode
/// ordinaire nommée « Prepare » dans MiraAdminView, et plus aucun rôle ni réglage en jeu.
/// </summary>
public static class HarmonyNamesTests
{
    private static readonly Regex Reserved = new(
        @"^[ \t]*(?:public|private|internal|protected)[^\n=;(]*\s(Prepare|Cleanup)\s*\(([^)]*)\)", RegexOptions.Multiline);

    // Méthode ordinaire nommée « Prepare », sans paramètre, que Harmony appelle donc au chargement
    // du mod : elle ne fait que lancer plus tôt le chargement d'une image et n'a jamais planté.
    // Connue depuis le 23 décembre 2026, à renommer ; aucune autre ne doit s'y ajouter.
    private static readonly HashSet<string> Known = new(StringComparer.Ordinal) { "Features/Roles/PortalMaker/PortalPad.cs" };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Harmony : aucune méthode ordinaire nommée « Prepare » ou « Cleanup » dans un fichier de patchs", NoReservedNames));
        tests.Add(("Harmony : la recherche des noms réservés reconnaît une déclaration, pas un appel", SearchWorks));
    }

    private static void NoReservedNames()
    {
        var root = Root();
        var files = 0;
        var wrong = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.StartsWith("tests/") || relative.StartsWith("obj/") || relative.StartsWith("bin/") || relative.StartsWith(".claude/")) continue;

            var text = File.ReadAllText(file);
            if (!text.Contains("[HarmonyPatch", StringComparison.Ordinal)) continue;

            files++;
            foreach (Match match in Reserved.Matches(text))
            {
                // La forme que Harmony attend, écrite exprès : elle reçoit la méthode à modifier.
                if (match.Groups[2].Value.Contains("MethodBase", StringComparison.Ordinal) || Known.Contains(relative)) continue;

                wrong.Add($"{relative}, ligne {text[..match.Index].Count(character => character == '\n') + 1} : {match.Groups[1].Value}");
            }
        }

        Check.True(files >= 20, $"Fichiers de patchs trouvés : {files}");
        Check.True(wrong.Count == 0, $"Noms réservés par Harmony dans un fichier de patchs : {string.Join(" ; ", wrong)}");
    }

    private static void SearchWorks()
    {
        Check.True(Reserved.IsMatch("    private static void Prepare(MapBehaviour map)\n"), "Déclaration privée");
        Check.True(Reserved.IsMatch("    public static bool Cleanup()\n"), "Déclaration publique");
        Check.True(!Reserved.IsMatch("            Prepare(__instance);\n"), "Simple appel");
        Check.True(!Reserved.IsMatch("    private static void PrepareColors(MapBehaviour map)\n"), "Autre nom qui commence pareil");
        Check.Equal("MethodBase? original", Reserved.Match("    public static bool Prepare(MethodBase? original)\n").Groups[2].Value, "Paramètres relevés");
    }

    private static string Root()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ProjetMogus.csproj"))) return directory.FullName;
        }

        throw new InvalidOperationException("Dossier du mod introuvable à partir du dossier des tests.");
    }
}
