using MiraAPI.Utilities.Assets;
using ProjetMogus.Editions.IA;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Morceau de <see cref="Visuals"/> propre à la version IA : les images et la mélodie d'origine,
/// affichées exactement comme avant la séparation en deux versions (mêmes fichiers, même
/// chargement par MiraAPI, mêmes densités). Seule la trace du Ninja a changé : c'est le tas de
/// feuilles commun aux deux versions (<see cref="Visuals.AddNinjaTrace"/>).
/// </summary>
/// <remarks>
/// Aucune classe n'est déclarée dans ce morceau : elle s'intercalerait parmi les classes communes
/// et changerait leur ordre dans la DLL, que MiraAPI suit pour numéroter. Les classes propres à
/// la version vont dans l'espace de noms <c>ProjetMogus.Editions</c>.
/// </remarks>
public static partial class Visuals
{
    /// <summary>Nom court de cette version, pour le journal.</summary>
    public const string EditionName = "IA";

    /// <summary>Clé du texte qui nomme cette version sur la page d'accueil.</summary>
    public const string EditionTextKey = TextKeys.EditionAi;

    private const string EditionDetails = "« OG », comme original : images et mélodie d'origine, faites par IA";

    // Symbole d'évent de secours : hauteur de 1 unité, la taille réelle vient de l'échelle du repère.
    private const int VentSymbolWidth = 66;
    private const int VentSymbolHeight = 46;

    private static readonly LoadableAsset<Sprite> SheriffShootImage = Image("TirSherif");
    private static readonly LoadableAsset<Sprite> ThiefStealImage = Image("Voler");
    private static readonly LoadableAsset<Sprite> MediumAskImage = Image("Interroger");
    private static readonly LoadableAsset<Sprite> NinjaImage = Image("Ninja");
    private static readonly LoadableAsset<Sprite> SoulImage = Image("Ame");
    private static readonly LoadableAsset<Sprite> ArrowImage = Image("Fleche");

    /// <summary>Bouton « Tirer » du Shérif.</summary>
    public static LoadableAsset<Sprite> SheriffShoot => SheriffShootImage;

    /// <summary>Bouton « Voler » du Voleur.</summary>
    public static LoadableAsset<Sprite> ThiefSteal => ThiefStealImage;

    /// <summary>Bouton « Interroger » du Médium.</summary>
    public static LoadableAsset<Sprite> MediumAsk => MediumAskImage;

    /// <summary>Bouton du Ninja sans marque (« Marquer »).</summary>
    public static LoadableAsset<Sprite> NinjaMark => NinjaImage;

    /// <summary>Bouton du Ninja avec une marque (« Assassiner ») : la même image dans cette version.</summary>
    public static LoadableAsset<Sprite> NinjaStrike => NinjaImage;

    /// <summary>Icône du Médecin dans les menus : l'image de son bouton.</summary>
    public static LoadableAsset<Sprite> IconMedic => MedicShield;

    /// <summary>Icône du Médium dans les menus : l'image de son bouton.</summary>
    public static LoadableAsset<Sprite> IconMedium => MediumAskImage;

    /// <summary>Repère d'une boîte du Farceur sur sa carte : l'image de la boîte posée.</summary>
    public static LoadableAsset<Sprite> BoxOnPlayerMap => BoxOnMap;

    /// <summary>
    /// Image des flèches de bord d'écran (blanche à bord sombre, teintée par celui qui l'affiche),
    /// ou nul tant qu'elle n'est pas disponible : l'appelant redemande plus tard.
    /// </summary>
    public static Sprite? Arrow() => ArrowImage.LoadAsset();

    /// <summary>
    /// Image d'une flèche de bord d'écran montrée sans teinte (celle du Ninja) : la même image,
    /// noire à bord blanc quand rien ne la teinte.
    /// </summary>
    public static Sprite? DarkArrow() => ArrowImage.LoadAsset();

    /// <summary>
    /// Symbole d'un évent sur la carte quand l'image de l'évent du jeu manque, à cette couleur ;
    /// nul si cette version n'en a pas (il n'y a alors rien à montrer pour l'instant).
    /// </summary>
    public static Sprite? VentSymbol(Color color) =>
        VentShape.CreateVent(VentSymbolWidth, VentSymbolHeight, 1f, color);

    /// <summary>
    /// Image de secours de l'âme du Médium, si le fantôme animé du jeu ne peut pas être montré :
    /// l'image fixe d'origine, comme avant. Rend ce qui a été posé, pour le journal.
    /// </summary>
    /// <param name="soul">Objet de l'âme, déjà placé et mis à l'échelle par l'appelant.</param>
    /// <param name="alpha">Opacité de l'âme.</param>
    public static string? AddSpareSoul(GameObject soul, float alpha)
    {
        var renderer = soul.AddComponent<SpriteRenderer>();
        renderer.sprite = SoulImage.LoadAsset();
        renderer.color = new Color(1f, 1f, 1f, alpha);
        return "image fixe d'origine de la version OG";
    }

    /// <summary>
    /// Faux : cette version garde les lignes de l'écran des rôles telles que MiraAPI les colore
    /// (à la couleur du rôle), comme avant la séparation en deux versions.
    /// </summary>
    public static bool RestylesRoleLines => false;

    /// <summary>Couleurs de la ligne d'un rôle sur l'écran des rôles. Ici, rien ne change : rend faux.</summary>
    /// <param name="roleColor">Couleur du rôle.</param>
    /// <param name="line">Fond de la ligne.</param>
    /// <param name="text">Couleur du nom du rôle et de la roue dentée.</param>
    public static bool RoleLineColors(Color roleColor, out Color line, out Color text)
    {
        line = roleColor;
        text = roleColor;
        return false;
    }

    // Chargement d'origine : celui de MiraAPI, à la densité demandée.
    private static LoadableAsset<Sprite> Load(string name, float pixelsPerUnit) =>
        new LoadableResourceAsset(ResourceName(name + ".png"), ModAssembly, pixelsPerUnit);
}
