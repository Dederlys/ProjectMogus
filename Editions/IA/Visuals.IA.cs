using MiraAPI.Utilities.Assets;
using ProjetMogus.Editions.IA;
using ProjetMogus.Localization;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Morceau de <see cref="Visuals"/> propre à la version IA : les images et la mélodie d'origine,
/// affichées exactement comme avant la séparation en deux versions (mêmes fichiers, même
/// chargement par MiraAPI, mêmes densités).
/// </summary>
public static partial class Visuals
{
    /// <summary>Nom court de cette version, pour le journal.</summary>
    public const string EditionName = "IA";

    /// <summary>Clé du texte qui nomme cette version sur la page d'accueil.</summary>
    public const string EditionTextKey = TextKeys.EditionAi;

    private const string EditionDetails = "images et mélodie d'origine, faites par IA";

    // Échelle de la trace du Ninja : son image fait 2,4 unités de large telle quelle ; à moitié,
    // elle a à peu près la largeur d'un joueur.
    private const float NinjaTraceScale = 0.5f;

    // Symbole d'évent de secours : hauteur de 1 unité, la taille réelle vient de l'échelle du repère.
    private const int VentSymbolWidth = 66;
    private const int VentSymbolHeight = 46;

    private static readonly LoadableAsset<Sprite> SheriffShootImage = Image("TirSherif");
    private static readonly LoadableAsset<Sprite> ThiefStealImage = Image("Voler");
    private static readonly LoadableAsset<Sprite> MediumAskImage = Image("Interroger");
    private static readonly LoadableAsset<Sprite> NinjaImage = Image("Ninja");
    private static readonly LoadableAsset<Sprite> TrapperIconImage = Image("IconePiege");
    private static readonly LoadableAsset<Sprite> SoulImage = Image("Ame");
    private static readonly LoadableAsset<Sprite> ArrowImage = Image("Fleche");

    // Feuilles qui partent du centre vers l'extérieur (choix de l'utilisateur, 4 décembre 2026),
    // dessinées en blanc et gris par script : la couleur de la trace les teinte.
    private static readonly LoadableAsset<Sprite> NinjaTraceImage = Image("TraceNinja");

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

    /// <summary>Icône du Trappeur dans les menus.</summary>
    public static LoadableAsset<Sprite> IconTrapper => TrapperIconImage;

    /// <summary>Repère d'une boîte du Farceur sur sa carte : l'image de la boîte posée.</summary>
    public static LoadableAsset<Sprite> BoxOnPlayerMap => BoxOnMap;

    /// <summary>
    /// Image des flèches de bord d'écran (blanche à bord sombre, teintée par celui qui l'affiche),
    /// ou nul tant qu'elle n'est pas disponible : l'appelant redemande plus tard.
    /// </summary>
    public static Sprite? Arrow() => ArrowImage.LoadAsset();

    /// <summary>
    /// Symbole d'un évent sur la carte quand l'image de l'évent du jeu manque, à cette couleur ;
    /// nul si cette version n'en a pas (il n'y a alors rien à montrer pour l'instant).
    /// </summary>
    public static Sprite? VentSymbol(Color color) =>
        VentShape.CreateVent(VentSymbolWidth, VentSymbolHeight, 1f, color);

    /// <summary>Donne son apparence à l'âme du Médium : une image fixe, à cette opacité.</summary>
    /// <param name="soul">Objet de l'âme, déjà placé et mis à l'échelle par l'appelant.</param>
    public static void AddSoul(GameObject soul, float alpha)
    {
        var renderer = soul.AddComponent<SpriteRenderer>();
        renderer.sprite = SoulImage.LoadAsset();
        renderer.color = new Color(1f, 1f, 1f, alpha);
    }

    /// <summary>Donne son apparence à une trace du Ninja et rend de quoi la teinter.</summary>
    /// <param name="trace">Objet de la trace, déjà placé par l'appelant.</param>
    /// <param name="x">Position de la trace sur la carte.</param>
    /// <param name="y">Position de la trace sur la carte.</param>
    /// <param name="sentFromHere">Vrai chez le joueur qui a envoyé la trace (le Ninja).</param>
    public static ITintedView AddNinjaTrace(GameObject trace, float x, float y, bool sentFromHere)
    {
        trace.transform.localScale = Vector3.one * NinjaTraceScale;
        var renderer = trace.AddComponent<SpriteRenderer>();
        renderer.sprite = NinjaTraceImage.LoadAsset();
        return new SingleImage(renderer);
    }

    // Chargement d'origine : celui de MiraAPI, à la densité demandée.
    private static LoadableAsset<Sprite> Load(string name, float pixelsPerUnit) =>
        new LoadableResourceAsset(ResourceName(name + ".png"), ModAssembly, pixelsPerUnit);

    private sealed class SingleImage : ITintedView
    {
        private readonly SpriteRenderer _renderer;

        public SingleImage(SpriteRenderer renderer) => _renderer = renderer;

        public void SetColor(Color color)
        {
            if (_renderer != null) _renderer.color = color;
        }

        // Rien d'autre que l'image elle-même, qui part avec son objet.
        public void Release()
        {
        }
    }
}
