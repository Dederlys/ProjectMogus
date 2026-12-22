using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjetMogus.Tests;

/// <summary>
/// Images et sons du mod, vus depuis les fichiers du projet : un seul endroit du code les nomme
/// (Visuals), chaque version a les fichiers que son code demande, et rien de la version IA n'est
/// dans le dossier de la version artistes.
/// </summary>
public static class VisualsTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Images : aucun nom de fichier de Resources ailleurs que dans Visuals", NamedInOnePlaceOnly));
        tests.Add(("Images : la version IA a tous ses fichiers, sans fichier inutilisé", AiIsComplete));
        tests.Add(("Images : la version artistes n'a aucun fichier inutilisé", ArtistsHaveNoStrayFile));
        tests.Add(("Images : aucun fichier de la version artistes n'est identique à un fichier de la version IA", ArtistsShareNothingWithAi));
        tests.Add(("Images : la version artistes ne demande aucune des images laissées à la version IA", ArtistsAskForNoAiOnlyImage));
        tests.Add(("Images : les deux versions offrent les mêmes membres au reste du code", SameMembersInBothEditions));
    }

    private static void NamedInOnePlaceOnly()
    {
        var root = EditionFiles.Root();
        var forbidden = new Regex("LoadableResourceAsset|LoadableAudioResourceAsset|LoadSpriteFromPath|LoadTextureFromResourcePath|\"ProjetMogus\\.Resources\\.[^\"]*\\.(?:png|wav)");
        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.StartsWith("tests/") || relative.StartsWith("obj/") || relative.StartsWith("bin/") || relative.StartsWith(".")) continue;
            if (relative.StartsWith("Ui/Visuals/") || relative.StartsWith("Editions/")) continue;

            if (forbidden.IsMatch(File.ReadAllText(file))) offenders.Add(relative);
        }

        Check.True(offenders.Count == 0, $"Images ou sons chargés hors de Visuals : {string.Join(", ", offenders)}");
    }

    private static void AiIsComplete()
    {
        var wanted = EditionFiles.Wanted(EditionFiles.Ai);
        var present = EditionFiles.Present(EditionFiles.Ai);
        Check.True(wanted.Count > 50, $"Images demandées par le code : {wanted.Count}");

        var missing = wanted.Where(name => !present.ContainsKey(name)).ToList();
        var unused = present.Keys.Where(name => !wanted.Contains(name)).ToList();
        Check.True(missing.Count == 0, $"Fichiers absents de Resources/IA : {string.Join(", ", missing)}");
        Check.True(unused.Count == 0, $"Fichiers de Resources/IA que le code ne demande pas : {string.Join(", ", unused)}");
    }

    // Les fichiers encore à venir ne font pas échouer les tests : c'est la fabrication de la
    // version (outils\fabriquer-versions.ps1) qui refuse de livrer une DLL incomplète.
    private static void ArtistsHaveNoStrayFile()
    {
        var wanted = EditionFiles.Wanted(EditionFiles.Artists);
        var present = EditionFiles.Present(EditionFiles.Artists);
        var unused = present.Keys.Where(name => !wanted.Contains(name)).ToList();
        Check.True(unused.Count == 0, $"Fichiers de Resources/Artistes que le code ne demande pas : {string.Join(", ", unused)}");

        var missing = wanted.Where(name => !present.ContainsKey(name)).ToList();
        if (missing.Count > 0)
        {
            Console.WriteLine($"         (version artistes : {missing.Count} fichier(s) encore à venir : {string.Join(", ", missing)})");
        }
    }

    private static void ArtistsShareNothingWithAi()
    {
        var fromAi = EditionFiles.Files(EditionFiles.Ai).ToDictionary(file => DllReader.Hash(File.ReadAllBytes(file)), Path.GetFileName);
        var same = EditionFiles.Files(EditionFiles.Artists)
            .Where(file => fromAi.ContainsKey(DllReader.Hash(File.ReadAllBytes(file))))
            .Select(Path.GetFileName).ToList();
        Check.True(same.Count == 0, $"Fichiers de Resources/Artistes identiques à un fichier de Resources/IA : {string.Join(", ", same)}");
    }

    private static void ArtistsAskForNoAiOnlyImage()
    {
        // Remplacées par une image du jeu ou par le code, ou fondues dans une autre (PLAN, deux versions).
        var aiOnly = new[] { "TirSherif.png", "Voler.png", "Interroger.png", "Ame.png", "Fleche.png", "TraceNinja.png", "IconePiege.png" };
        var wanted = EditionFiles.Wanted(EditionFiles.Artists);
        var asked = aiOnly.Where(wanted.Contains).ToList();
        Check.True(asked.Count == 0, $"Images propres à la version IA demandées par la version artistes : {string.Join(", ", asked)}");
        Check.True(aiOnly.All(EditionFiles.Wanted(EditionFiles.Ai).Contains), "Ces images sont toutes dans la version IA");
    }

    private static void SameMembersInBothEditions()
    {
        var member = new Regex(@"^    public (?:const |static )[\w<>?\[\]. ]+? (\w+)(?:\(| =>| =|;)", RegexOptions.Multiline);
        var members = EditionFiles.Editions.ToDictionary(
            edition => edition,
            edition => EditionFiles.EditionSources(edition)
                .Where(file => Path.GetFileName(file).StartsWith("Visuals.", StringComparison.Ordinal))
                .SelectMany(file => member.Matches(File.ReadAllText(file)).Select(match => match.Groups[1].Value))
                .OrderBy(name => name, StringComparer.Ordinal).ToList());

        Check.True(members[EditionFiles.Ai].Count >= 10, $"Membres trouvés dans la version IA : {members[EditionFiles.Ai].Count}");
        Check.Equal(string.Join(", ", members[EditionFiles.Ai]), string.Join(", ", members[EditionFiles.Artists]), "Membres publics de Visuals propres à chaque version");
    }
}
