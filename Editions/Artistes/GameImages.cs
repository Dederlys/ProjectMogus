using System;
using AmongUs.GameOptions;
using MiraAPI.Utilities.Assets;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Editions.Artistes;

/// <summary>
/// Images que la version artistes prend dans le jeu au lieu de les embarquer : rien n'est
/// distribué, chaque joueur montre l'image de sa propre copie du jeu (règle du projet, comme
/// <c>SkeldVentSprite</c> et <c>PortalPad</c>). Tant qu'une image n'est pas disponible, rien
/// n'est montré à sa place et une ligne part au journal.
/// </summary>
internal static class GameImages
{
    // Taille à l'écran des images d'origine que ces images du jeu remplacent : un bouton ou une
    // icône de menu fait 1,12 unité de côté ; le dessin de la flèche, 0,53.
    private const float MenuIconSide = 1.12f;
    private const float ArrowDrawnSide = 0.53f;

    private static Sprite? _empty;
    private static Sprite? _arrow;
    private static Sprite? _darkArrow;
    private static Sprite? _menuGhost;
    private static bool _killLogged;
    private static bool _ghostLogged;
    private static bool _arrowLogged;

    /// <summary>
    /// Image du bouton Tuer du jeu, telle qu'il la montre : c'est elle que portent les boutons
    /// « Tirer » du Shérif et « Voler » du Voleur, déjà à sa place et sur sa touche.
    /// </summary>
    public static Sprite? KillButton()
    {
        var hud = HudManager.InstanceExists ? HudManager.Instance : null;
        var kill = hud != null ? hud.KillButton : null;
        var sprite = kill != null && kill.graphic != null ? kill.graphic.sprite : null;
        if (_killLogged) return sprite;

        _killLogged = true;
        if (sprite == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Images du jeu : bouton Tuer introuvable, les boutons « Tirer » et « Voler » n'ont pas d'image pour l'instant.");
        }
        else
        {
            ProjetMogusPlugin.Logger.LogInfo($"Images du jeu : boutons « Tirer » et « Voler » avec l'image « {sprite.name} » du bouton Tuer ({Size(sprite)}).");
        }

        return sprite;
    }

    /// <summary>
    /// Fantôme du jeu en image fixe : l'image du bouton « Hanter » des fantômes d'équipier. Sert
    /// au bouton « Interroger » du Médium.
    /// </summary>
    public static Sprite? Ghost()
    {
        Sprite? sprite = null;
        try
        {
            var manager = RoleManager.InstanceExists ? RoleManager.Instance : null;
            var role = manager != null ? manager.GetRole(RoleTypes.CrewmateGhost) : null;
            var ability = role != null ? role.Ability : null;
            sprite = ability != null ? ability.Image : null;
        }
        catch (Exception exception)
        {
            if (!_ghostLogged) ProjetMogusPlugin.Logger.LogWarning($"Images du jeu : fantôme du bouton « Hanter » illisible : {exception.Message}");
        }

        if (_ghostLogged) return sprite;

        _ghostLogged = true;
        if (sprite == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Images du jeu : fantôme du bouton « Hanter » introuvable, le Médium n'a pas d'image de bouton ni d'icône pour l'instant.");
        }
        else
        {
            ProjetMogusPlugin.Logger.LogInfo($"Images du jeu : bouton et icône du Médium avec le fantôme « {sprite.name} » du bouton « Hanter » ({Size(sprite)}).");
        }

        return sprite;
    }

    /// <summary>
    /// Le même fantôme pour les menus, ramené à la taille des autres icônes : même image du jeu,
    /// affichée plus ou moins dense. Si elle ne peut pas être remesurée, elle est montrée telle quelle.
    /// </summary>
    public static Sprite? MenuGhost()
    {
        if (_menuGhost != null) return _menuGhost;

        var ghost = Ghost();
        if (ghost == null) return null;

        try
        {
            var size = ghost.bounds.size;
            var side = Mathf.Max(size.x, size.y);
            if (side <= 0f || Mathf.Abs(side - MenuIconSide) < 0.02f) return ghost;

            _menuGhost = GameSpriteCopy.Make(ghost, point => point, "Menu", out _, out var packed, ghost.pixelsPerUnit * side / MenuIconSide);
            if (_menuGhost == null)
            {
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Images du jeu : fantôme « {ghost.name} » non remesuré pour les menus ({(packed ? "rangé serré dans sa planche" : "illisible")}) ; montré à sa taille d'origine ({Size(ghost)}).");
                return ghost;
            }

            ProjetMogusPlugin.Logger.LogInfo($"Images du jeu : icône du Médium dans les menus ramenée de {Size(ghost)} à {Size(_menuGhost)}, comme les autres icônes.");
            return _menuGhost;
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Images du jeu : fantôme non remesuré pour les menus, montré à sa taille d'origine : {exception.Message}");
            return ghost;
        }
    }

    /// <summary>
    /// Flèche de tâche du jeu, pour les flèches de bord d'écran du mod ; nul tant qu'aucune carte
    /// n'est chargée ou que la flèche n'y est pas trouvée (l'appelant redemande).
    /// </summary>
    /// <remarks>
    /// C'est une copie en mémoire, passée en niveaux de gris : la flèche du jeu a sa couleur, et
    /// une teinte par-dessus ne donnerait pas la couleur voulue par le rôle (une flèche jaune
    /// teintée en violet sort brune). En gris, le clair prend la teinte et le bord sombre reste
    /// sombre, comme sur la flèche d'origine du mod. Elle est aussi ramenée à sa taille.
    /// </remarks>
    public static Sprite? Arrow() =>
        MakeArrow(ref _arrow, ToGrey, "Grise", "copiée en gris pour prendre la teinte de chaque rôle");

    /// <summary>
    /// La même flèche en noir à bord clair, pour une flèche montrée sans teinte (celle du Ninja,
    /// noire dans la version d'origine) ; nul tant qu'elle n'est pas disponible.
    /// </summary>
    /// <remarks>
    /// Copie en gris inversé : le corps clair de la flèche du jeu devient noir, son bord sombre
    /// devient clair. C'est le dessin de la flèche d'origine du mod, noire à bord blanc.
    /// </remarks>
    public static Sprite? DarkArrow() =>
        MakeArrow(ref _darkArrow, ToInvertedGrey, "Noire", "copiée en noir à bord clair pour la flèche du Ninja");

    private static Sprite? MakeArrow(ref Sprite? made, Func<Color32, Color32> change, string suffix, string purpose)
    {
        if (made != null) return made;

        try
        {
            var source = FindTaskArrow();
            if (source == null)
            {
                if (!_arrowLogged)
                {
                    _arrowLogged = true;
                    ProjetMogusPlugin.Logger.LogWarning("Images du jeu : flèche de tâche introuvable sur cette carte pour l'instant ; les flèches du mod n'ont pas d'image, nouvel essai à chaque affichage.");
                }

                return null;
            }

            var size = source.bounds.size;
            var side = Mathf.Max(size.x, size.y);
            float? density = side > 0f ? source.pixelsPerUnit * side / ArrowDrawnSide : null;
            made = GameSpriteCopy.Make(source, change, suffix, out var changed, out var packed, density);
            if (made == null)
            {
                // Mieux qu'aucune flèche : celle du jeu telle quelle, à sa taille et à sa couleur.
                made = source;
                ProjetMogusPlugin.Logger.LogWarning(
                    $"Images du jeu : flèche « {source.name} » non recopiée ({(packed ? "rangée serrée dans sa planche" : "illisible")}) ; montrée telle quelle ({Size(source)}), à sa couleur.");
                return made;
            }

            ProjetMogusPlugin.Logger.LogInfo(
                $"Images du jeu : flèche de tâche « {source.name} » du jeu {purpose} ({changed} points), ramenée de {Size(source)} à {Size(made)}.");
            return made;
        }
        catch (Exception exception)
        {
            if (!_arrowLogged)
            {
                _arrowLogged = true;
                ProjetMogusPlugin.Logger.LogWarning($"Images du jeu : flèche de tâche illisible, les flèches du mod n'ont pas d'image : {exception.Message}");
            }

            return null;
        }
    }

    /// <summary>Image vide d'un seul point : ce que rend une image du jeu pas encore disponible.</summary>
    public static Sprite Empty()
    {
        if (_empty != null) return _empty;

        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixels32(new Color32[1]);
        texture.Apply(false, true);
        _empty = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        _empty.name = "ProjetMogusVide";
        _empty.hideFlags = HideFlags.HideAndDontSave;
        return _empty;
    }

    // Le plus clair des trois composants : le jaune vif de la flèche devient blanc, son bord noir reste noir.
    private static Color32 ToGrey(Color32 point)
    {
        var grey = Math.Max(point.r, Math.Max(point.g, point.b));
        return new Color32(grey, grey, grey, point.a);
    }

    // L'inverse : le jaune vif de la flèche devient noir, son bord noir devient blanc.
    private static Color32 ToInvertedGrey(Color32 point)
    {
        var grey = (byte)(255 - Math.Max(point.r, Math.Max(point.g, point.b)));
        return new Color32(grey, grey, grey, point.a);
    }

    // Chaque tâche de la carte porte sa flèche (celle qui mène à son étape suivante) : la première trouvée suffit.
    private static Sprite? FindTaskArrow()
    {
        var ship = ShipStatus.Instance;
        if (ship == null) return null;

        return ArrowIn(ship.CommonTasks) ?? ArrowIn(ship.ShortTasks) ?? ArrowIn(ship.LongTasks);
    }

    private static Sprite? ArrowIn(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>? tasks)
    {
        if (tasks == null) return null;

        foreach (var task in tasks)
        {
            var arrow = task != null ? task.Arrow : null;
            var image = arrow != null ? arrow.image : null;
            if (image == null && arrow != null) image = arrow.GetComponent<SpriteRenderer>();
            if (image != null && image.sprite != null) return image.sprite;
        }

        return null;
    }

    private static string Size(Sprite sprite)
    {
        var size = sprite.bounds.size;
        return FormattableString.Invariant($"{size.x:0.00} x {size.y:0.00} unité");
    }
}

/// <summary>
/// Image du jeu présentée comme une image du mod, pour MiraAPI (boutons, icônes de menu). Elle
/// est redemandée au jeu à chaque fois : le jeu peut la décharger d'une partie à l'autre. Tant
/// qu'elle manque, c'est une image vide.
/// </summary>
internal sealed class GameImage : LoadableAsset<Sprite>
{
    private readonly Func<Sprite?> _find;

    public GameImage(Func<Sprite?> find) => _find = find;

    public override Sprite LoadAsset()
    {
        var sprite = _find();
        return sprite != null ? sprite : GameImages.Empty();
    }
}
