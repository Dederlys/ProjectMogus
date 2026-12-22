using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ProjetMogus.Tests;

/// <summary>
/// Les deux DLL du mod (images IA, images d'artistes) doivent pouvoir jouer ensemble dans la même
/// partie. Reactor ne compare que l'identifiant et le numéro des mods à la connexion, et MiraAPI
/// numérote rôles, modificateurs et réglages dans l'ordre des classes de la DLL : tout ce qui
/// touche au réseau doit donc être identique, dans le même ordre, dans les deux. Ces tests lisent
/// les DLL compilées (tester.ps1 les compile avant) et comparent.
/// </summary>
public static class EditionsDllTests
{
    private const string EditionNamespace = "ProjetMogus.Editions.";

    // La seule classe commune dont le contenu change d'une version à l'autre : elle est en deux morceaux.
    private const string VisualsClass = "ProjetMogus.Ui.Visuals";

    private const string PluginClass = "ProjetMogus.ProjetMogusPlugin";

    // Attributs qui font exister quelque chose pour les autres joueurs ou pour MiraAPI.
    private static readonly string[] NetworkAttributes =
    {
        "MethodRpc", "RegisterCustomRpc", "RegisterEvent", "RegisterEventContainer", "HarmonyPatch",
        "ModdedNumberOption", "ModdedToggleOption", "ModdedEnumOption",
    };

    // Classes de base et interfaces que MiraAPI découvre et numérote.
    private static readonly string[] DiscoveredBases =
    {
        "ICustomRole", "Modifier", "AbstractOptionGroup", "CustomActionButton", "CustomGameMode", "BasePlugin", "IMiraPlugin",
    };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Deux versions : même nom d'assembly, même identifiant, même numéro", SameIdentity));
        tests.Add(("Deux versions : mêmes classes communes, dans le même ordre", SameTypesInSameOrder));
        tests.Add(("Deux versions : mêmes fonctions, champs et attributs dans chaque classe commune", SameMembers));
        tests.Add(("Deux versions : mêmes messages réseau, mêmes numéros, même ordre", SameRpcs));
        tests.Add(("Deux versions : mêmes rôles, modificateurs, groupes de réglages et boutons, dans le même ordre", SameDiscoveredTypes));
        tests.Add(("Deux versions : rien qui touche au réseau ou à MiraAPI dans le code propre à une version", NothingNetworkedInEditions));
        tests.Add(("Deux versions : mêmes textes et mêmes ressources communes", SameCommonResources));
        tests.Add(("Version IA : ressources complètes, identiques aux fichiers du projet", () => NoResourceProblem(EditionFiles.Ai, allowMissing: false)));
        tests.Add(("Version artistes : ressources identiques aux fichiers du projet, rien de la version IA", () => NoResourceProblem(EditionFiles.Artists, allowMissing: true)));
    }

    private static DllReader Dll(string edition)
    {
        var path = EditionFiles.DllPath(edition);
        Check.True(File.Exists(path), $"DLL de la version {edition} absente ({path}) : lancer tester.ps1, qui compile les deux versions avant les tests.");
        return DllReader.Read(path);
    }

    private static List<DllType> CommonTypes(DllReader dll) =>
        dll.Types.Where(type => !type.FullName.StartsWith(EditionNamespace, StringComparison.Ordinal) && !type.IsCompilerMade).ToList();

    private static List<DllType> EditionTypes(DllReader dll) =>
        dll.Types.Where(type => type.FullName.StartsWith(EditionNamespace, StringComparison.Ordinal)).ToList();

    private static void SameIdentity()
    {
        var ai = Dll(EditionFiles.Ai);
        var artists = Dll(EditionFiles.Artists);
        Check.Equal("ProjetMogus", ai.AssemblyName, "Nom de l'assembly de la version IA");
        Check.Equal(ai.AssemblyName, artists.AssemblyName, "Nom de l'assembly");
        Check.Equal(ai.AssemblyVersion, artists.AssemblyVersion, "Numéro de l'assembly");

        var pluginAi = ai.Types.Single(type => type.FullName == PluginClass);
        var pluginArtists = artists.Types.Single(type => type.FullName == PluginClass);
        foreach (var constant in new[] { "Id", "Name", "Version" })
        {
            Check.True(pluginAi.TextConstants.ContainsKey(constant), $"Constante {constant} du mod introuvable");
            Check.Equal(pluginAi.TextConstants[constant], pluginArtists.TextConstants[constant], $"Constante {constant} du mod");
        }

        Check.Equal("fr.projetmogus.mod", pluginAi.TextConstants["Id"], "Identifiant du mod");
    }

    private static void SameTypesInSameOrder()
    {
        var ai = CommonTypes(Dll(EditionFiles.Ai)).Select(type => type.FullName).ToList();
        var artists = CommonTypes(Dll(EditionFiles.Artists)).Select(type => type.FullName).ToList();
        Check.True(ai.Count > 300, $"Classes communes trouvées : {ai.Count}");
        Check.True(ai.SequenceEqual(artists), "Classes communes ou ordre différents : " + FirstDifference(ai, artists));
    }

    private static void SameMembers()
    {
        var ai = CommonTypes(Dll(EditionFiles.Ai)).ToDictionary(type => type.FullName);
        foreach (var type in CommonTypes(Dll(EditionFiles.Artists)))
        {
            if (type.FullName == VisualsClass) continue;

            Check.True(ai.TryGetValue(type.FullName, out var other), $"{type.FullName} absente de la version IA");
            Check.Equal(Describe(other!), Describe(type), type.FullName);
        }
    }

    private static void SameRpcs()
    {
        var ai = Rpcs(Dll(EditionFiles.Ai));
        var artists = Rpcs(Dll(EditionFiles.Artists));
        Check.True(ai.Count >= 10, $"Messages réseau trouvés : {ai.Count}");
        Check.True(ai.SequenceEqual(artists), "Messages réseau différents : " + FirstDifference(ai, artists));
        Check.Equal(ai.Count, ai.Select(rpc => rpc.Split(' ')[0]).Distinct().Count(), "Numéros de message tous différents");
    }

    private static void SameDiscoveredTypes()
    {
        var ai = Discovered(Dll(EditionFiles.Ai).Types);
        var artists = Discovered(Dll(EditionFiles.Artists).Types);
        Check.True(ai.Count(line => line.Contains("ICustomRole")) >= 24, $"Rôles trouvés : {ai.Count(line => line.Contains("ICustomRole"))}");
        Check.True(ai.Count(line => line.Contains("Modifier")) >= 4, "Modificateurs trouvés");
        Check.True(ai.Count(line => line.Contains("AbstractOptionGroup")) >= 20, "Groupes de réglages trouvés");
        Check.True(ai.SequenceEqual(artists), "Classes découvertes par MiraAPI différentes : " + FirstDifference(ai, artists));
    }

    private static void NothingNetworkedInEditions()
    {
        foreach (var edition in EditionFiles.Editions)
        {
            var types = EditionTypes(Dll(edition));
            Check.True(types.Count > 0, $"Aucune classe propre à la version {edition} trouvée");

            var discovered = Discovered(types);
            Check.True(discovered.Count == 0, $"Version {edition}, classes que MiraAPI découvrirait dans le code propre à la version : {string.Join(" ; ", discovered)}");

            var attributed = types
                .SelectMany(type => type.Attributes.Select(attribute => (type.FullName, attribute))
                    .Concat(type.Methods.SelectMany(method => method.Attributes.Select(attribute => (FullName: type.FullName + "." + method.Name, attribute: attribute.Name)))))
                .Where(item => NetworkAttributes.Any(name => item.attribute.Contains(name, StringComparison.Ordinal)))
                .Select(item => $"{item.FullName} [{item.attribute}]").ToList();
            Check.True(attributed.Count == 0, $"Version {edition}, attributs de réseau, d'évènement, de réglage ou de patch dans le code propre à la version : {string.Join(" ; ", attributed)}");
        }

        // Le morceau de Visuals propre à chaque version est dans une classe commune : même contrôle sur elle.
        foreach (var edition in EditionFiles.Editions)
        {
            var visuals = Dll(edition).Types.Where(type => type.FullName == VisualsClass || type.FullName.StartsWith(VisualsClass + "/", StringComparison.Ordinal));
            var attributed = visuals
                .SelectMany(type => type.Methods.SelectMany(method => method.Attributes.Select(attribute => $"{type.FullName}.{method.Name} [{attribute.Name}]")))
                .Where(line => NetworkAttributes.Any(name => line.Contains("[" , StringComparison.Ordinal) && line[line.IndexOf('[')..].Contains(name, StringComparison.Ordinal)))
                .ToList();
            Check.True(attributed.Count == 0, $"Version {edition}, attributs de réseau dans Visuals : {string.Join(" ; ", attributed)}");
        }
    }

    private static void SameCommonResources()
    {
        var ai = Dll(EditionFiles.Ai).Resources;
        var artists = Dll(EditionFiles.Artists).Resources;
        var common = EditionFiles.Locales().Keys
            .Concat(EditionFiles.Files(EditionFiles.Common).Select(file => EditionFiles.ResourcePrefix + Path.GetFileName(file))).ToList();
        Check.True(common.Count >= 3, $"Ressources communes : {common.Count}");

        foreach (var name in common)
        {
            Check.True(ai.ContainsKey(name), $"{name} absente de la version IA");
            Check.True(artists.ContainsKey(name), $"{name} absente de la version artistes");
            Check.Equal(ai[name], artists[name], $"Contenu de {name}");
        }
    }

    private static void NoResourceProblem(string edition, bool allowMissing)
    {
        var problems = EditionCheck.Problems(edition, Dll(edition), out var embedded);
        Check.True(embedded > 0, "Aucune ressource embarquée");
        // Les images d'artistes encore à venir sont listées par la fabrication, qui refuse alors de livrer.
        if (allowMissing) problems = problems.Where(problem => !problem.Contains("absent(s) de la DLL", StringComparison.Ordinal)).ToList();
        Check.True(problems.Count == 0, string.Join(" | ", problems));
    }

    // Classes que MiraAPI découvre, dans l'ordre de la DLL, avec ce qui les fait découvrir.
    private static List<string> Discovered(IEnumerable<DllType> types)
    {
        var all = types.ToList();
        var byName = all.ToDictionary(type => type.FullName);
        var found = new List<string>();
        foreach (var type in all.Where(type => !type.IsCompilerMade))
        {
            var reasons = new List<string>();
            // On remonte les classes de base du mod jusqu'à la première qui n'est pas à lui.
            for (var current = type; current != null;)
            {
                reasons.AddRange(current.Interfaces.Where(IsDiscovered));
                if (IsDiscovered(current.BaseType)) reasons.Add(current.BaseType);
                if (!byName.TryGetValue(current.BaseType, out current)) break;
            }

            if (reasons.Count > 0) found.Add($"{type.FullName} : {string.Join(", ", reasons.Distinct())}");
        }

        return found;
    }

    private static bool IsDiscovered(string name) => DiscoveredBases.Any(part => name.Contains(part, StringComparison.Ordinal));

    private static List<string> Rpcs(DllReader dll) =>
        dll.Types.SelectMany(type => type.Methods.SelectMany(method => method.Attributes
                .Where(attribute => attribute.Name.Contains("MethodRpc", StringComparison.Ordinal))
                .Select(attribute => $"{attribute.Number} {type.FullName}.{method.Name}")))
            .ToList();

    private static string Describe(DllType type) =>
        $"base {type.BaseType} | interfaces {string.Join(",", type.Interfaces)} | attributs {string.Join(",", type.Attributes)} | " +
        $"champs {string.Join(",", type.Fields)} | fonctions {string.Join(",", type.Methods.Select(method => method.Name + "[" + string.Join(",", method.Attributes.Select(attribute => attribute.Name)) + "]"))}";

    private static string FirstDifference(List<string> first, List<string> second)
    {
        for (var i = 0; i < Math.Max(first.Count, second.Count); i++)
        {
            var a = i < first.Count ? first[i] : "(rien)";
            var b = i < second.Count ? second[i] : "(rien)";
            if (a != b) return $"au rang {i}, « {a} » dans la version IA et « {b} » dans la version artistes.";
        }

        return "aucune.";
    }
}
