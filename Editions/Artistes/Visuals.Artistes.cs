using MiraAPI.Utilities.Assets;
using ProjetMogus.Editions.Artistes;
using ProjetMogus.Features.Roles.Engineer;
using ProjetMogus.Features.Roles.Medium;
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
/// jeu, en image fixe, au bouton et au menu ; flèches avec la flèche de tâche du jeu ;
/// deux images pour le bouton du Ninja ; une icône de menu à
/// part pour le Médecin ; les boîtes du Farceur sur sa carte avec l'image de son bouton ; pas de
/// symbole d'évent de secours ; lignes de l'écran des rôles assombries, texte presque blanc.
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

    private const string EditionDetails = "« Starlight » : images d'artistes et images lues dans le jeu, aucune image ni son fait par IA";

    private static readonly LoadableAsset<Sprite> KillButtonImage = new GameImage(GameImages.KillButton);
    private static readonly LoadableAsset<Sprite> GhostImage = new GameImage(GameImages.Ghost);
    private static readonly LoadableAsset<Sprite> MenuGhostImage = new GameImage(GameImages.MenuGhost);
    private static readonly LoadableAsset<Sprite> NinjaMarkImage = Image("Ninja");

    // Images sans équivalent du même nom dans la version IA : chacune prend la place d'une image d'origine.
    private static readonly LoadableAsset<Sprite> NinjaStrikeImage = LoadLike("NinjaAssassiner", "Ninja");
    private static readonly LoadableAsset<Sprite> MedicIconImage = LoadLike("IconeBouclier", "Bouclier");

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

    /// <summary>Repère d'une boîte du Farceur sur sa carte : l'image de son bouton.</summary>
    public static LoadableAsset<Sprite> BoxOnPlayerMap => BoxButton;

    /// <summary>
    /// Image des flèches de bord d'écran (claire à bord sombre, teintée par celui qui l'affiche) :
    /// la flèche de tâche du jeu. Nul tant qu'elle n'est pas disponible : l'appelant redemande plus tard.
    /// </summary>
    public static Sprite? Arrow() => GameImages.Arrow();

    /// <summary>
    /// Image d'une flèche de bord d'écran montrée sans teinte (celle du Ninja) : la flèche de
    /// tâche du jeu en noir à bord clair, comme la flèche d'origine. Nul tant qu'elle n'est pas disponible.
    /// </summary>
    public static Sprite? DarkArrow() => GameImages.DarkArrow();

    /// <summary>
    /// Symbole d'un évent sur la carte quand l'image de l'évent du jeu manque : cette version
    /// n'en a pas (il serait dessiné par le code du mod), il n'y a rien à montrer pour l'instant.
    /// </summary>
    public static Sprite? VentSymbol(Color color) => null;

    /// <summary>
    /// Image de secours de l'âme du Médium, si le fantôme animé du jeu ne peut pas être montré :
    /// le fantôme du bouton « Hanter », déjà celui du bouton « Interroger ». Rend ce qui a été
    /// posé, pour le journal, ou nul si cette image manque aussi.
    /// </summary>
    /// <param name="soul">Objet de l'âme, déjà placé et mis à l'échelle par l'appelant.</param>
    /// <param name="alpha">Opacité de l'âme.</param>
    public static string? AddSpareSoul(GameObject soul, float alpha)
    {
        var ghost = GameImages.Ghost();
        if (ghost == null) return null;

        // Haute comme le corps de l'âme d'origine, et à sa place dans l'objet de l'âme.
        var holder = new GameObject("Fantome") { layer = soul.layer };
        holder.transform.SetParent(soul.transform, false);
        var bounds = ghost.bounds;
        var scale = bounds.size.y > 0f ? MediumRules.SoulDrawnHeight / bounds.size.y : 1f;
        holder.transform.localScale = new Vector3(scale, scale, 1f);
        holder.transform.localPosition = new Vector3(-bounds.center.x * scale, -MediumRules.SoulBodyBelowCenter - (bounds.center.y * scale), 0f);
        var renderer = holder.AddComponent<SpriteRenderer>();
        renderer.sprite = ghost;
        renderer.color = new Color(1f, 1f, 1f, alpha);
        return $"fantôme « {ghost.name} » du bouton « Hanter »";
    }

    /// <summary>
    /// Vrai : les lignes de l'écran des rôles sont assombries et leur texte éclairci, parce que
    /// beaucoup d'icônes de cette version ont la couleur de leur rôle (<see cref="RoleLineColorRules"/>).
    /// </summary>
    public static bool RestylesRoleLines => true;

    /// <summary>Couleurs de la ligne d'un rôle sur l'écran des rôles.</summary>
    /// <param name="roleColor">Couleur du rôle.</param>
    /// <param name="line">Fond de la ligne : la couleur du rôle, assombrie s'il le faut.</param>
    /// <param name="text">Couleur du nom du rôle et de la roue dentée : presque blanche.</param>
    public static bool RoleLineColors(Color roleColor, out Color line, out Color text)
    {
        // Le bleu de l'Ingénieur reste vif à la limite ordinaire : il a la sienne.
        Color32 role = roleColor;
        Color32 engineer = ModEngineerRole.Color;
        var limit = role.r == engineer.r && role.g == engineer.g && role.b == engineer.b
            ? RoleLineColorRules.SaturatedBlueMaxLuminance
            : RoleLineColorRules.MaxLuminance;
        var (lineRed, lineGreen, lineBlue) = RoleLineColorRules.Line(roleColor.r, roleColor.g, roleColor.b, limit);
        var (textRed, textGreen, textBlue) = RoleLineColorRules.Text(roleColor.r, roleColor.g, roleColor.b);
        line = new Color(lineRed, lineGreen, lineBlue, roleColor.a);
        text = new Color(textRed, textGreen, textBlue, 1f);
        return true;
    }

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
