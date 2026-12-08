using MiraAPI.Translation;

namespace ProjetMogus.Localization;

/// <summary>
/// Textes du mod dans la langue réglée dans le jeu (anglais par défaut). Sert aux textes que
/// le mod construit lui-même ; les titres d'options, noms de groupes et noms de boutons sont
/// traduits par MiraAPI à partir de leur clé (voir <see cref="TextKeys"/>).
/// </summary>
public static class Texts
{
    /// <summary>
    /// Déclare à MiraAPI les fichiers de langue embarqués dans la DLL
    /// (Resources/Locale/&lt;langue&gt;.xml). À appeler une fois, au chargement du mod.
    /// </summary>
    public static void Register()
    {
        MiraLocaleManager.Register(ProjetMogusPlugin.Id, typeof(Texts).Assembly);

        var languages = new System.Collections.Generic.List<string>();
        foreach (var (language, texts) in MiraLocaleManager.Locale)
        {
            if (texts.ContainsKey(TextKeys.Rotation)) languages.Add(language.ToString());
        }

        // Sans fichier chargé, le jeu afficherait les clés à la place des textes.
        if (languages.Count == 0)
        {
            ProjetMogusPlugin.Logger.LogError("Traductions : aucun fichier de langue chargé, les réglages afficheront leur clé.");
        }
        else
        {
            ProjetMogusPlugin.Logger.LogInfo($"Traductions chargées : {string.Join(", ", languages)} (anglais par défaut pour les autres langues).");
        }
    }

    /// <summary>Texte de la clé dans la langue du jeu, ou en anglais s'il n'est pas traduit.</summary>
    public static string Get(string key) => MiraLocaleManager.Get(key, key);

    /// <summary>
    /// Comme <see cref="Get"/>, en remplaçant chaque repère (« %name% ») par sa valeur.
    /// </summary>
    public static string Format(string key, params (string Marker, string Value)[] values)
    {
        var text = Get(key);
        foreach (var (marker, value) in values)
        {
            text = text.Replace(marker, value);
        }

        return text;
    }
}
