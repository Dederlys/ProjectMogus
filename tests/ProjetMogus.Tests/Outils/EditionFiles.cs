using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjetMogus.Tests;

/// <summary>
/// Les deux versions du mod vues depuis les fichiers du projet : quelles images et quels sons le
/// code de chacune demande, lesquels sont dans ses dossiers, et où est sa DLL.
/// </summary>
public static class EditionFiles
{
    public const string Ai = "IA";
    public const string Artists = "Artistes";
    public const string Common = "Commun";
    public const string ResourcePrefix = "ProjetMogus.Resources.";

    public static readonly string[] Editions = { Ai, Artists };

    private static readonly Regex ImageName = new("(?:Image|LoadLike)\\(\"(\\w+)\"", RegexOptions.Compiled);
    private static readonly Regex SoundName = new("Sound\\(\"(\\w+)\"\\)", RegexOptions.Compiled);
    private static readonly Regex FileName = new("ResourceName\\(\"([\\w.]+)\"\\)", RegexOptions.Compiled);

    /// <summary>Dossier du mod : le premier, en remontant, qui contient ProjetMogus.csproj.</summary>
    public static string Root()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "ProjetMogus.csproj"))) return folder.FullName;
        }

        throw new InvalidOperationException("Dossier du mod introuvable à partir du dossier des tests.");
    }

    /// <summary>DLL de cette version, là où la compilation la pose.</summary>
    public static string DllPath(string edition) => Path.Combine(Root(), "bin", "Release", edition, "ProjetMogus.dll");

    /// <summary>Fichiers de code propres à cette version.</summary>
    public static string[] EditionSources(string edition) =>
        Directory.GetFiles(Path.Combine(Root(), "Editions", edition), "*.cs", SearchOption.AllDirectories);

    /// <summary>
    /// Images et sons (noms de fichier) que le code de cette version demande : ceux du catalogue
    /// commun et ceux de son propre morceau.
    /// </summary>
    public static SortedSet<string> Wanted(string edition)
    {
        var sources = EditionSources(edition).Append(Path.Combine(Root(), "Ui", "Visuals", "Visuals.cs"));
        var wanted = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            var text = File.ReadAllText(source);
            foreach (Match match in ImageName.Matches(text)) wanted.Add(match.Groups[1].Value + ".png");
            foreach (Match match in SoundName.Matches(text)) wanted.Add(match.Groups[1].Value + ".wav");
            foreach (Match match in FileName.Matches(text)) wanted.Add(match.Groups[1].Value);
        }

        return wanted;
    }

    /// <summary>Images et sons présents pour cette version : nom de fichier, puis chemin (dossier commun ou le sien).</summary>
    public static SortedDictionary<string, string> Present(string edition)
    {
        var present = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var folder in new[] { Common, edition })
        {
            foreach (var file in Files(folder))
            {
                var name = Path.GetFileName(file);
                if (present.TryGetValue(name, out var other))
                {
                    throw new InvalidOperationException($"« {name} » est à la fois dans {Path.GetDirectoryName(other)} et dans {Path.GetDirectoryName(file)}.");
                }

                present[name] = file;
            }
        }

        return present;
    }

    /// <summary>Images et sons d'un dossier de Resources (sans les textes).</summary>
    public static IEnumerable<string> Files(string folder)
    {
        var path = Path.Combine(Root(), "Resources", folder);
        if (!Directory.Exists(path)) return Array.Empty<string>();

        return Directory.GetFiles(path).Where(file => file.EndsWith(".png", StringComparison.Ordinal) || file.EndsWith(".wav", StringComparison.Ordinal));
    }

    /// <summary>Fichiers de langue, communs aux deux versions : nom de ressource, puis chemin.</summary>
    public static SortedDictionary<string, string> Locales()
    {
        var locales = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(Path.Combine(Root(), "Resources", Common, "Locale"), "*.xml"))
        {
            locales[ResourcePrefix + "Locale." + Path.GetFileName(file)] = file;
        }

        return locales;
    }
}

/// <summary>
/// Contrôle d'une DLL avant de la livrer : ses ressources sont exactement celles que le code de
/// sa version demande, chacune identique au fichier du projet, et la version artistes n'embarque
/// rien qui soit dans la version IA. Appelé par outils\fabriquer-versions.ps1.
/// </summary>
public static class EditionCheck
{
    /// <summary>Écrit le résultat et rend le nombre de défauts (0 : la DLL peut être livrée).</summary>
    public static int Run(string edition, string? dllPath = null)
    {
        if (!EditionFiles.Editions.Contains(edition))
        {
            Console.WriteLine($"Version inconnue : « {edition} ». Valeurs possibles : {string.Join(", ", EditionFiles.Editions)}.");
            return 1;
        }

        var path = dllPath ?? EditionFiles.DllPath(edition);
        if (!File.Exists(path))
        {
            Console.WriteLine($"DLL de la version {edition} introuvable : {path}");
            return 1;
        }

        var problems = Problems(edition, DllReader.Read(path), out var embedded);
        Console.WriteLine($"Version {edition} : {path}");
        Console.WriteLine($"  {embedded} ressource(s) embarquée(s).");
        foreach (var problem in problems) Console.WriteLine("  DEFAUT  " + problem);
        Console.WriteLine(problems.Count == 0 ? "  Ressources conformes." : $"  {problems.Count} défaut(s) : cette DLL ne doit pas être livrée.");
        return problems.Count;
    }

    /// <summary>Défauts des ressources de cette DLL, un par ligne ; liste vide si tout est conforme.</summary>
    public static List<string> Problems(string edition, DllReader dll, out int embedded)
    {
        var problems = new List<string>();
        var wanted = EditionFiles.Wanted(edition);
        var present = EditionFiles.Present(edition);
        var locales = EditionFiles.Locales();
        embedded = dll.Resources.Count;

        var missing = wanted.Where(name => !dll.Resources.ContainsKey(EditionFiles.ResourcePrefix + name)).ToList();
        if (missing.Count > 0)
        {
            problems.Add($"{missing.Count} image(s) ou son(s) demandé(s) par le code et absent(s) de la DLL : {string.Join(", ", missing)}");
        }

        foreach (var locale in locales.Keys.Where(name => !dll.Resources.ContainsKey(name)))
        {
            problems.Add($"fichier de langue absent de la DLL : {locale}");
        }

        foreach (var (resource, hash) in dll.Resources.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            string? file;
            if (locales.TryGetValue(resource, out file))
            {
                // Rien de plus à dire d'un fichier de langue : il doit seulement être celui du projet.
            }
            else
            {
                var name = resource.StartsWith(EditionFiles.ResourcePrefix, StringComparison.Ordinal) ? resource[EditionFiles.ResourcePrefix.Length..] : resource;
                if (!wanted.Contains(name)) problems.Add($"ressource que le code de cette version ne demande pas : {resource}");
                present.TryGetValue(name, out file);
            }

            if (file == null) continue;
            if (DllReader.Hash(File.ReadAllBytes(file)) != hash)
            {
                problems.Add($"{resource} n'est pas identique à {Path.GetRelativePath(EditionFiles.Root(), file)} (DLL à refaire ?)");
            }
        }

        if (edition == EditionFiles.Artists)
        {
            // Empreinte de chaque image et son de la version IA : aucun ne doit être dans cette DLL, sous aucun nom.
            var fromAi = EditionFiles.Files(EditionFiles.Ai).ToDictionary(file => DllReader.Hash(File.ReadAllBytes(file)), Path.GetFileName);
            foreach (var (resource, hash) in dll.Resources)
            {
                if (fromAi.TryGetValue(hash, out var same)) problems.Add($"{resource} est identique à {same} de la version IA");
            }
        }

        return problems;
    }
}
