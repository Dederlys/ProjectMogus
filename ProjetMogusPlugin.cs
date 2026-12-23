using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using MiraAPI;
using MiraAPI.PluginLoading;
using ProjetMogus.Localization;
using Reactor;
using Reactor.Networking;
using Reactor.Networking.Attributes;
using Reactor.Utilities;

namespace ProjetMogus;

// Règles pour rester compatible Android (Starlight) avec la même DLL :
// - pas de [BepInProcess("Among Us.exe")] : le nom du processus diffère sur Android ;
// - ne rien écrire dans Paths.GameRootPath (non inscriptible) : passer par Config ;
// - pas d'API propre à Windows, pas de saisie clavier seule.
[BepInPlugin(Id, Name, Version)]
[BepInDependency(ReactorPlugin.Id)]
[BepInDependency(MiraApiPlugin.Id)]
[ReactorModFlags(ModFlags.RequireOnAllClients)]
public class ProjetMogusPlugin : BasePlugin, IMiraPlugin
{
    public const string Id = "fr.projetmogus.mod";
    public const string Name = "ProjetMogus";
    public const string Version = "0.1.15";

    public static ManualLogSource Logger { get; private set; } = null!;

    /// <summary>Fichier de config du mod (options MiraAPI et état interne).</summary>
    public static ConfigFile Settings { get; private set; } = null!;

    private Harmony Harmony { get; } = new(Id);

    /// <summary>Titre de l'onglet du mod dans le menu d'options du lobby.</summary>
    public string OptionsTitleText => "Projet\nMogus";

    public ConfigFile GetConfigFile() => Config;

    public override void Load()
    {
        Logger = Log;
        Settings = Config;
        // Textes anglais et français du mod, avant que MiraAPI ne construise les menus.
        Texts.Register();
        // Laquelle des deux versions du mod tourne (images d'origine ou images d'artistes) : même
        // nom de fichier et même numéro, donc dit au journal et sur la page d'accueil.
        Ui.Visuals.LogEdition();
        // Nom et version du mod sur la page d'accueil, sous ceux de Reactor, BepInEx et MiraAPI.
        // Accueil seulement : rien d'ajouté sous le ping pendant la partie.
        RegisterCredits();
        // Chaque fonctionnalité vit dans Features/<Nom> : MiraAPI découvre seul les groupes
        // d'options, rôles et modes de jeu de l'assembly ; Harmony applique leurs patchs.
        Harmony.PatchAll(typeof(ProjetMogusPlugin).Assembly);
        // Un évènement de MiraAPI rangé dans une classe à patchs ne serait plus appelé, sans
        // erreur : le journal dit combien de classes d'évènements sont saines.
        Journal.EventContainerCheck.Run(typeof(ProjetMogusPlugin).Assembly);
        // Le mod tire lui-même les rôles et les modificateurs : MiraAPI a deux interrupteurs
        // publics pour cela, éteints ici et vérifiés à chaque tirage.
        Features.Roles.Distribution.RoleDistributionPatches.TakeOverDraw();
        Features.Roles.OneModifier.TakeOverDraw();
        Logger.LogInfo("Tirages des rôles et des modificateurs : pris par le mod (interrupteurs publics de MiraAPI éteints).");
    }

    // Une ligne par nom de version, dont une seule s'affiche : Reactor garde le texte donné ici,
    // mais demande à chaque affichage si la ligne doit se montrer. Le numéro reste seul à sa
    // place : Reactor le compare d'un joueur à l'autre, la version des images n'y entre pas.
    // Le même nom dans plusieurs langues (« OG », « Starlight ») ne s'enregistre qu'une fois :
    // Reactor refuse un nom déjà pris et l'écrit en erreur au journal.
    private static void RegisterCredits()
    {
        var languagesOf = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<MiraAPI.Translation.MiraLanguage>>();
        foreach (var (language, edition) in Texts.InEveryLanguage(Ui.Visuals.EditionTextKey))
        {
            if (!languagesOf.TryGetValue(edition, out var languages)) languagesOf[edition] = languages = new();
            languages.Add(language);
        }

        foreach (var (edition, languages) in languagesOf)
        {
            var shownIn = languages;
            ReactorCredits.Register($"Projet Mogus ({edition})", Version, false,
                location => location == ReactorCredits.Location.MainMenu && shownIn.Contains(Texts.ShownLanguage(Ui.Visuals.EditionTextKey)));
        }
    }
}
