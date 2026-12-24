using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProjetMogus.Journal;

namespace ProjetMogus.Tests;

/// <summary>
/// Les évènements de MiraAPI ne vivent jamais dans une classe à patchs Harmony : depuis
/// MiraAPI 0.6.2, une telle classe est sautée à l'enregistrement et ses évènements ne sont
/// plus appelés, sans aucune erreur. Le contrôle se fait ici sur les sources, et au chargement
/// du mod sur la DLL (<see cref="EventContainerRules"/>).
/// </summary>
public static class EventContainerRulesTests
{
    // Une déclaration de type, précédée de ses attributs (un par ligne, comme dans le projet).
    private static readonly Regex TypeDeclaration = new(
        @"^[ \t]*(?:(?:public|internal|private|protected|static|sealed|abstract|partial)\s+)*(?:class|struct|record)\s+(\w+)",
        RegexOptions.Compiled);

    private static readonly Regex EventHandler = new(@"^[ \t]*\[RegisterEvent[\](]", RegexOptions.Compiled);

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Évènements : une classe saine est comptée avec ses gestionnaires", HealthyContainerIsCounted));
        tests.Add(("Évènements : une classe à patchs Harmony est signalée, jamais comptée", HarmonyClassIsReported));
        tests.Add(("Évènements : une classe sans [RegisterEventContainer] est signalée", MissingContainerIsReported));
        tests.Add(("Évènements : une classe sans gestionnaire n'est ni comptée ni signalée", ClassWithoutHandlerIsIgnored));
        tests.Add(("Évènements : la lecture des sources reconnaît une classe mixte et une classe imbriquée", ScannerReadsSample));
        tests.Add(("Évènements : aucune classe du mod ne mêle évènements et patchs Harmony", NoMixedClassInSources));
        tests.Add(("Évènements : le mod garde ses 26 classes et 49 gestionnaires", SourcesKeepAllHandlers));
    }

    private static void HealthyContainerIsCounted()
    {
        var (containers, handlers, problems) = EventContainerRules.Check(new[]
        {
            ("DeputyState+Events", true, false, 4),
            ("BaitEvents", true, false, 1),
        });

        Check.Equal(2, containers, "Classes saines");
        Check.Equal(5, handlers, "Gestionnaires");
        Check.Equal(0, problems.Count, "Défauts");
    }

    private static void HarmonyClassIsReported()
    {
        var (containers, handlers, problems) = EventContainerRules.Check(new[]
        {
            ("DeputyState", true, true, 4),
        });

        Check.Equal(0, containers, "Classes saines");
        Check.Equal(0, handlers, "Gestionnaires");
        Check.Equal(1, problems.Count, "Défauts");
        Check.True(problems[0].Contains("DeputyState") && problems[0].Contains("Harmony"), $"Le défaut nomme la classe et la cause : {problems[0]}");
    }

    private static void MissingContainerIsReported()
    {
        var (containers, _, problems) = EventContainerRules.Check(new[]
        {
            ("Oubli", false, false, 2),
        });

        Check.Equal(0, containers, "Classes saines");
        Check.Equal(1, problems.Count, "Défauts");
        Check.True(problems[0].Contains("RegisterEventContainer"), $"Le défaut dit quel attribut manque : {problems[0]}");
    }

    private static void ClassWithoutHandlerIsIgnored()
    {
        var (containers, handlers, problems) = EventContainerRules.Check(new[]
        {
            ("DeputyState", false, true, 0),
            ("Vide", true, false, 0),
        });

        Check.Equal(0, containers, "Classes saines");
        Check.Equal(0, handlers, "Gestionnaires");
        Check.Equal(0, problems.Count, "Défauts");
    }

    private static void ScannerReadsSample()
    {
        const string sample = """
            [RegisterEventContainer]
            [HarmonyPatch]
            public static class Mixte
            {
                [RegisterEvent]
                public static void OnA(AEvent e) { }

                [HarmonyPostfix]
                public static void Patch() { }
            }

            [HarmonyPatch]
            public static class Saine
            {
                [HarmonyPostfix]
                public static void Patch() { }

                [RegisterEventContainer]
                public static class Events
                {
                    [RegisterEvent]
                    public static void OnA(AEvent e) { }

                    [RegisterEvent(-10)]
                    public static void OnB(BEvent e) { }
                }
            }
            """;

        var types = Scan("exemple.cs", sample).ToList();
        var (containers, handlers, problems) = EventContainerRules.Check(types);

        Check.Equal(1, containers, "Classes saines de l'exemple");
        Check.Equal(2, handlers, "Gestionnaires de l'exemple");
        Check.Equal(1, problems.Count, "Défauts de l'exemple");
        Check.True(problems[0].Contains("Mixte"), $"La classe mixte est nommée : {problems[0]}");
    }

    private static void NoMixedClassInSources()
    {
        var (_, _, problems) = EventContainerRules.Check(ScanMod());
        Check.True(problems.Count == 0, string.Join("\n         ", problems));
    }

    private static void SourcesKeepAllHandlers()
    {
        // À mettre à jour quand un évènement est ajouté ou retiré : un écart non voulu signale
        // un gestionnaire perdu en route. Le mod écrit les deux mêmes nombres à son chargement.
        var (containers, handlers, _) = EventContainerRules.Check(ScanMod());
        Check.Equal(26, containers, "Classes d'évènements du mod");
        Check.Equal(49, handlers, "Gestionnaires d'évènements du mod");
    }

    private static IEnumerable<(string Name, bool IsContainer, bool HasHarmony, int Handlers)> ScanMod()
    {
        var root = Root();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            // « .claude/ » : copies de travail du dépôt (worktrees), qui compteraient tout en double.
            if (relative.StartsWith("tests/") || relative.StartsWith("obj/") || relative.StartsWith("bin/") || relative.StartsWith(".claude/")) continue;
            if (relative.Contains("/obj/") || relative.Contains("/bin/")) continue;

            foreach (var type in Scan(relative, File.ReadAllText(file)))
            {
                yield return type;
            }
        }
    }

    /// <summary>
    /// Types d'un fichier source, avec les attributs posés juste au-dessus de leur déclaration
    /// et le nombre de <c>[RegisterEvent]</c> qu'ils contiennent directement (ceux d'une classe
    /// imbriquée comptent pour elle, pas pour la classe qui l'entoure).
    /// </summary>
    private static IEnumerable<(string Name, bool IsContainer, bool HasHarmony, int Handlers)> Scan(string file, string text)
    {
        var found = new List<(string Name, bool IsContainer, bool HasHarmony, int Handlers)>();
        // Types ouverts : place dans « found » et profondeur d'accolades de leur corps.
        var open = new Stack<(int Index, int Depth)>();
        var attributes = new List<string>();
        (string Name, bool IsContainer, bool HasHarmony)? pending = null;
        var depth = 0;

        foreach (var raw in text.Split('\n'))
        {
            var line = StripStringsAndComments(raw);
            var trimmed = line.Trim();

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                if (EventHandler.IsMatch(line) && !trimmed.StartsWith("[RegisterEventContainer", StringComparison.Ordinal) && open.Count > 0)
                {
                    var (index, _) = open.Peek();
                    var type = found[index];
                    found[index] = (type.Name, type.IsContainer, type.HasHarmony, type.Handlers + 1);
                }

                attributes.Add(trimmed);
                continue;
            }

            var declaration = TypeDeclaration.Match(line);
            if (declaration.Success)
            {
                pending = (
                    $"{file} : {declaration.Groups[1].Value}",
                    attributes.Any(attribute => attribute.StartsWith("[RegisterEventContainer", StringComparison.Ordinal)),
                    attributes.Any(attribute => attribute.StartsWith("[Harmony", StringComparison.Ordinal)));
            }

            if (trimmed.Length > 0) attributes.Clear();

            foreach (var character in line)
            {
                if (character == '{')
                {
                    depth++;
                    if (pending != null)
                    {
                        found.Add((pending.Value.Name, pending.Value.IsContainer, pending.Value.HasHarmony, 0));
                        open.Push((found.Count - 1, depth));
                        pending = null;
                    }
                }
                else if (character == '}')
                {
                    if (open.Count > 0 && open.Peek().Depth == depth) open.Pop();
                    depth--;
                }
            }
        }

        return found;
    }

    // Les accolades d'un texte ou d'un commentaire ne comptent pas.
    private static string StripStringsAndComments(string line)
    {
        var withoutStrings = Regex.Replace(line, "\"(?:\\\\.|[^\"\\\\])*\"", "\"\"");
        var comment = withoutStrings.IndexOf("//", StringComparison.Ordinal);
        return comment >= 0 ? withoutStrings[..comment] : withoutStrings;
    }

    private static string Root()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ProjetMogus.csproj"))) return directory.FullName;
        }

        throw new InvalidOperationException("Racine du projet introuvable (ProjetMogus.csproj).");
    }
}
