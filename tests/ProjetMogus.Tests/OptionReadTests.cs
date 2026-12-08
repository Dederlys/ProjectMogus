using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjetMogus.Tests;

/// <summary>
/// Lecture des réglages. MiraAPI remplace la lecture de chaque réglage au chargement du mod, mais
/// Reactor compile les messages réseau avant. Sans NoInlining, le compilateur recopie dans le
/// message la lecture d'origine, qui rend toujours la valeur par défaut. Vu le 8 décembre 2026 :
/// Vautour gagnant à 3 corps (défaut) avec un réglage à 4.
/// </summary>
public static class OptionReadTests
{
    private static readonly Regex Option = new(@"^\s*\[Modded(Number|Toggle|Enum)Option", RegexOptions.Multiline);
    private static readonly Regex Protected = new(@"\{ \[MethodImpl\(MethodImplOptions\.NoInlining\)\] get; set; \}");

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Réglages : chaque lecture est protégée, pour que les messages réseau suivent le réglage", EveryOptionIsProtected));
    }

    private static void EveryOptionIsProtected()
    {
        var root = Root();
        var total = 0;
        var wrong = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "Features"), "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            var starts = Option.Matches(text).Select(match => match.Index).Append(text.Length).ToList();
            for (var i = 0; i + 1 < starts.Count; i++)
            {
                total++;
                if (!Protected.IsMatch(text[starts[i]..starts[i + 1]]))
                {
                    wrong.Add($"{Path.GetFileName(file)}, ligne {text[..starts[i]].Count(character => character == '\n') + 1}");
                }
            }
        }

        Check.True(total >= 252, $"Réglages trouvés : {total}");
        Check.True(wrong.Count == 0, $"Réglages sans NoInlining : {string.Join(" ; ", wrong)}");
    }

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "ProjetMogus.csproj"))) folder = folder.Parent;
        return folder?.FullName ?? throw new InvalidOperationException("Racine du projet introuvable");
    }
}