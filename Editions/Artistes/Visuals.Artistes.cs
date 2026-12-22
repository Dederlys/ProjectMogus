using MiraAPI.Utilities.Assets;
using ProjetMogus.Editions.Artistes;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Morceau de <see cref="Visuals"/> propre à la version artistes : des images d'artistes sous
/// licence libre (crédits dans Resources\Artistes\CREDITS.md), des images lues dans le jeu, et
/// rien de fait par IA. C'est la version donnée à Starlight.
/// </summary>
/// <remarks>
/// Les fichiers d'artistes n'ont ni la taille ni les marges des images d'origine : chacun est
/// montré à la place de l'image d'origine du même nom (<see cref="FittedImage"/>). Ce qui change
/// par rapport à la version IA, au-delà des fichiers :
/// boutons « Tirer » et « Voler » avec l'image du bouton Tuer du jeu ; Médium avec le fantôme du
/// jeu (fixe au bouton et au menu, animé pour les âmes) ; flèches avec la flèche de tâche du jeu ;
/// trace du Ninja en tas de feuilles ; deux images pour le bouton du Ninja ; une icône de menu à
/// part pour le Médecin ; le Trappeur avec la même image au bouton et au menu ; les boîtes du
/// Farceur sur sa carte avec l'image de son bouton ; pas de symbole d'évent de secours.
/// <para>
/// Aucune classe n'est déclarée dans ce morceau : elle s'intercalerait parmi les classes communes
/// et changerait leur ordre dans la DLL, que MiraAPI suit pour numéroter. Les classes propres à
/// la version vont dans l'espace de noms <c>ProjetMogus.Editions</c>.
/// </para>
/// </remarks>
public static partial class Visuals
{
    /// <summary>Nom court de cette version, pour le journal.</summary>
    public const string EditionName = "Artistes";

    /// <summary>Clé du texte qui nomme cette version sur la page d'accueil.</summary>
    public const string EditionTextKey = TextKeys.EditionArtists;

    private const string EditionDetails = "images d'artistes et images lues dans le jeu, aucune image ni son fait par IA";

    // Les deux feuilles du tas, en unités du dessin (docs/propositions/ninja-feuilles.py) : la
    // première fait 23 x 19, la seconde 20 x 23. Un point par unité : c'est le tas qui les ramène
    // aux unités du jeu.
    private static readonly ImageFrame FirstLeafFrame = new(23, 19, 23, 19, 0f, 0f);
    private static readonly ImageFrame SecondLeafFrame = new(20, 23, 20, 23, 0f, 0f);
    private const float LeafPixelsPerUnit = 1f;

    private static readonly LoadableAsset<Sprite> KillButtonImage = new GameImage(GameImages.KillButton);
    private static readonly LoadableAsset<Sprite> GhostImage = new GameImage(GameImages.Ghost);
    private static readonly LoadableAsset<Sprite> MenuGhostImage = new GameImage(GameImages.MenuGhost);
    private static readonly LoadableAsset<Sprite> NinjaMarkImage = Image("Ninja");

    // Images sans équivalent du même nom dans la version IA : chacune prend la place d'une image d'origine.
    private static readonly LoadableAsset<Sprite> NinjaStrikeImage = LoadLike("NinjaAssassiner", "Ninja");
    private static readonly LoadableAsset<Sprite> MedicIconImage = LoadLike("IconeBouclier", "Bouclier");

    private static readonly LoadableAsset<Sprite> FirstLeafImage =
        new FittedImage(ResourceName("Feuille1.png"), ModAssembly, FirstLeafFrame, LeafPixelsPerUnit);

    private static readonly LoadableAsset<Sprite> SecondLeafImage =
        new FittedImage(ResourceName("Feuille2.png"), ModAssembly, SecondLeafFrame, LeafPixelsPerUnit);

    /// <summary>Bouton « Tirer » du Shérif : l'image du bouton Tuer du jeu.</summary>
    public static LoadableAsset<Sprite> SheriffShoot => KillButtonImage;

    /// <summary>Bouton « Voler » du Voleur : l'image du bouton Tuer du jeu.</summary>
    public static LoadableAsset<Sprite> ThiefSteal => KillButtonImage;

    /// <summary>Bouton « Interroger » du Médium : le fantôme du jeu, en image fixe.</summary>
    public static LoadableAsset<Sprite> MediumAsk => GhostImage;

    /// <summary>Bouton du Ninja sans marque (« Marquer ») : l'étoile.</summary>
    public static LoadableAsset<Sprite> NinjaMark => NinjaMarkImage;

    /// <summary>Bouton du Ninja avec une marque (« Assassiner ») : le sabre.</summary>
    public static LoadableAsset<Sprite> NinjaStrike => NinjaStrikeImage;

    /// <summary>Icône du Médecin dans les menus : le bouclier à la couleur du rôle (celui du bouton a la couleur du bouclier en jeu).</summary>
    public static LoadableAsset<Sprite> IconMedic => MedicIconImage;

    /// <summary>Icône du Médium dans les menus : le fantôme du jeu, à la taille des autres icônes.</summary>
    public static LoadableAsset<Sprite> IconMedium => MenuGhostImage;

    /// <summary>Icône du Trappeur dans les menus : l'image de son bouton.</summary>
    public static LoadableAsset<Sprite> IconTrapper => TrapButton;

    /// <summary>Repère d'une boîte du Farceur sur sa carte : l'image de son bouton.</summary>
    public static LoadableAsset<Sprite> BoxOnPlayerMap => BoxButton;

    /// <summary>
    /// Image des flèches de bord d'écran (claire à bord sombre, teintée par celui qui l'affiche) :
    /// la flèche de tâche du jeu. Nul tant qu'elle n'est pas disponible : l'appelant redemande plus tard.
    /// </summary>
    public static Sprite? Arrow() => GameImages.Arrow();

    /// <summary>
    /// Symbole d'un évent sur la carte quand l'image de l'évent du jeu manque : cette version
    /// n'en a pas (il serait dessiné par le code du mod), il n'y a rien à montrer pour l'instant.
    /// </summary>
    public static Sprite? VentSymbol(Color color) => null;

    /// <summary>Donne son apparence à l'âme du Médium : le fantôme animé du jeu, à cette opacité.</summary>
    /// <param name="soul">Objet de l'âme, déjà placé et mis à l'échelle par l'appelant.</param>
    public static void AddSoul(GameObject soul, float alpha) => GhostSoul.Add(soul, alpha);

    /// <summary>Donne son apparence à une trace du Ninja (un tas de feuilles) et rend de quoi la teinter.</summary>
    /// <param name="trace">Objet de la trace, déjà placé par l'appelant.</param>
    /// <param name="x">Position de la trace sur la carte : le tas en est tiré, le même chez tous.</param>
    /// <param name="y">Position de la trace sur la carte.</param>
    /// <param name="sentFromHere">Vrai chez le joueur qui a envoyé la trace (le Ninja).</param>
    public static ITintedView AddNinjaTrace(GameObject trace, float x, float y, bool sentFromHere) =>
        LeafHeap.Add(trace, x, y, sentFromHere, new[] { FirstLeafImage.LoadAsset(), SecondLeafImage.LoadAsset() });

    // Image d'artiste, montrée à la place de l'image d'origine du même nom.
    private static LoadableAsset<Sprite> Load(string name, float pixelsPerUnit) => LoadLike(name, name, pixelsPerUnit);

    // Image d'artiste, montrée à la place de l'image d'origine nommée « original ».
    private static LoadableAsset<Sprite> LoadLike(string name, string original, float pixelsPerUnit = DefaultPixelsPerUnit)
    {
        var frame = OriginalFrames.Of(original)
            ?? throw new System.InvalidOperationException($"Image « {name} » : l'image d'origine « {original} » dont elle doit prendre la place n'est pas mesurée (OriginalFrames).");
        return new FittedImage(ResourceName(name + ".png"), ModAssembly, frame, pixelsPerUnit);
    }
}
