using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Roles.Trickster;
using ProjetMogus.Ui;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Option « Évents sur la carte » : chaque évent est montré sur la carte du jeu par le
/// symbole de l'évent fermé de The Skeld, et tous les évents qui communiquent entre eux ont la même couleur. Les liens sont
/// lus sur les évents au moment où la carte s'ouvre : les réseaux modifiés par le mod (Polus,
/// The Skeld) sont donc montrés tels qu'ils sont réellement. Voir <see cref="VentGroups"/>.
/// Tant que l'image de l'évent n'a pas pu être lue dans le jeu, la carte montre le symbole de
/// secours de <see cref="Visuals.VentSymbol"/> ; s'il n'y en a pas, elle ne montre rien et
/// réessaie jusqu'à ce que l'image arrive.
/// Le réglage vaut aussi pour la table d'administration des cartes qui en ont une (demande de
/// l'utilisateur du 25 décembre 2026) : c'est la même carte, ouverte en mode comptage. Les évents
/// y restent derrière les personnages comptés. Qui les voit, où et à quelle profondeur :
/// <see cref="VentMapRules"/>.
/// </summary>
[HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Show))]
public static class VentMapMarkers
{
    /// <summary>Hauteur d'un symbole par rapport au repère « vous êtes ici ».</summary>
    // Mesuré sur la capture de référence de l'utilisateur (3 décembre) : l'évent fait environ
    // les deux tiers de la hauteur du personnage, pour une largeur à peu près égale à la sienne.
    // Réglé en comparant deux captures : à 0,65 le rendu en jeu était 1,5 fois trop petit
    // (l'image du repère « vous êtes ici » est plus haute que le personnage visible).
    private const float SizeComparedToHerePoint = 0.98f;

    /// <summary>Hauteur d'un symbole si le repère « vous êtes ici » n'a pas d'image.</summary>
    private const float FallbackSize = 0.2f;

    /// <summary>
    /// Couleur des réseaux, dans l'ordre voulu par l'utilisateur : réseau 1 rouge, réseau 2
    /// bleu, réseau 3 vert. Les suivantes servent aux cartes qui ont plus de trois réseaux
    /// (The Skeld d'origine en a six). Les réseaux sont numérotés dans l'ordre des
    /// identifiants de leur premier évent.
    /// </summary>
    private static readonly (string Name, Color Color)[] Palette =
    {
        ("rouge", new Color(0.95f, 0.20f, 0.20f)),
        ("bleu", new Color(0.20f, 0.50f, 1.00f)),
        ("vert", new Color(0.25f, 0.85f, 0.30f)),
        ("jaune", new Color(1.00f, 0.90f, 0.15f)),
        ("orange", new Color(1.00f, 0.55f, 0.10f)),
        ("violet", new Color(0.65f, 0.35f, 0.95f)),
        ("rose", new Color(1.00f, 0.50f, 0.80f)),
        ("cyan", new Color(0.20f, 0.90f, 0.90f)),
    };

    private static readonly (string Name, Color Color) AloneColor = ("gris", new Color(0.60f, 0.60f, 0.60f));

    /// <summary>Écart entre deux essais quand ni l'image du jeu ni un symbole de secours ne sont là.</summary>
    private const float RetrySeconds = 0.5f;

    private static readonly Dictionary<int, Sprite> Sprites = new();
    private static GameObject? _container;
    private static string _lastJournal = string.Empty;
    private static bool _retrying;

    public static void Postfix(MapBehaviour __instance, MapOptions opts)
    {
        // Refait à chaque ouverture : les liens et le rôle du joueur peuvent avoir changé.
        if (_container != null) Object.Destroy(_container);
        _container = null;

        var ship = ShipStatus.Instance;
        if (ship == null || !__instance.IsOpen) return;

        var setting = OptionGroupSingleton<MapDisplayOptions>.Instance.VentsOnMap;
        var view = ViewOf(opts != null ? opts.Mode : MapOptions.Modes.Normal);
        var player = PlayerControl.LocalPlayer;
        var impostor = player != null && player.Data != null && player.Data.Role != null && player.Data.Role.IsImpostor;
        var reason = VentMapRules.WhyHidden(setting, view, impostor);
        if (reason != null)
        {
            Journal($"Évents sur la carte : non affichés sur la {VentMapRules.Name(view)} ({reason}).");
            return;
        }

        // Les boîtes du Farceur devenues évents ne sont pas des évents de la carte : seul le
        // Farceur les a sur la sienne, avec le dessin de la boîte (TricksterMapMarkers). Sans ce
        // tri, chaque joueur voyait où elles sont et qu'elles sont reliées (séance du 19 décembre 2026).
        var everyVent = ship.GetComponentsInChildren<Vent>(true);
        var vents = everyVent.Where(vent => !TricksterState.IsBoxVent(vent)).OrderBy(vent => vent.Id).ToList();
        var boxes = everyVent.Length - vents.Count;

        var groups = VentGroups.Components(vents.Count, Links(vents));

        var here = __instance.HerePoint;
        var height = here.sprite != null
            ? here.sprite.bounds.size.y * here.transform.localScale.y * SizeComparedToHerePoint
            : FallbackSize;

        // L'image de l'évent fermé de The Skeld, teintée ; à défaut, le symbole de secours. Sans
        // l'un ni l'autre, rien n'est montré pour l'instant : nouvel essai tant que la carte est ouverte.
        var gameSprite = SkeldVentSprite.Sprite;
        if (gameSprite == null && SpriteFor(0) == null)
        {
            Journal("Évents sur la carte : image de l'évent du jeu pas encore disponible et pas de symbole de secours dans cette version ; rien n'est affiché, nouvel essai jusqu'à ce qu'elle arrive.");
            if (!_retrying) Coroutines.Start(CoRetry(__instance, opts));
            return;
        }

        _container = new GameObject("ProjetMogusEvents") { layer = here.gameObject.layer };
        _container.transform.SetParent(here.transform.parent, false);

        // Sur la table d'administration, les évents passent derrière les personnages comptés.
        var icons = view == VentMapView.AdminTable ? FarthestIconDepth(__instance, here.transform.parent) : null;
        var depth = VentMapRules.Depth(view, icons);

        // Même conversion que le jeu pour le repère « vous êtes ici » (MapBehaviour.FixedUpdate).
        var mirror = Mathf.Sign(ship.transform.localScale.x);
        for (var i = 0; i < vents.Count; i++)
        {
            var position = vents[i].transform.position / ship.MapScale;
            var marker = new GameObject("Event " + vents[i].name) { layer = here.gameObject.layer };
            marker.transform.SetParent(_container.transform, false);
            // Juste derrière le repère du joueur (z = -1), devant le dessin de la carte.
            marker.transform.localPosition = new Vector3(position.x * mirror, position.y, depth);

            // L'image du jeu se teinte ; le symbole de secours est déjà à la couleur du réseau.
            var sprite = gameSprite != null ? gameSprite : SpriteFor(groups[i]);
            if (sprite == null) continue;

            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (gameSprite != null) renderer.color = ColorOf(groups[i]).Color;

            // Même hauteur à l'écran quelle que soit la taille d'origine de l'image.
            var scale = height / sprite.bounds.size.y;
            marker.transform.localScale = new Vector3(scale, scale, 1f);
        }

        var symbol = gameSprite != null
            ? $"image du jeu « {gameSprite.name} » teintée"
            : "symbole de secours du mod (image de The Skeld pas encore disponible)";
        if (boxes > 0) symbol += $" ; {boxes} boîte(s) du Farceur écartée(s), montrées au Farceur seul";
        if (view == VentMapView.AdminTable)
        {
            symbol += string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "\n  profondeur : évents à {0:0.00} ; {1}",
                depth,
                icons == null
                    ? "aucun compteur trouvé sur cette table, profondeur habituelle gardée"
                    : string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "personnages comptés à {0:0.00} au plus loin, donc devant les évents{1}",
                        icons.Value,
                        depth > VentMapRules.MarkerDepth ? " (évents reculés pour rester derrière eux)" : string.Empty));
        }

        Journal(Describe(vents, groups, setting, impostor, view, symbol));
    }

    private static VentMapView ViewOf(MapOptions.Modes mode) => mode switch
    {
        MapOptions.Modes.Normal => VentMapView.Normal,
        MapOptions.Modes.Sabotage => VentMapView.Sabotage,
        MapOptions.Modes.CountOverlay => VentMapView.AdminTable,
        _ => VentMapView.Other,
    };

    /// <summary>
    /// Profondeur, dans le repère des évents, du personnage compté le plus éloigné de l'œil que
    /// la table peut montrer ; nul si la table n'a pas de compteur. Le jeu pose chaque personnage
    /// une unité devant son compteur (CounterArea.UpdateCount).
    /// </summary>
    private static float? FarthestIconDepth(MapBehaviour map, Transform frame)
    {
        var overlay = map.countOverlay;
        var areas = overlay != null ? overlay.CountAreas : null;
        if (areas == null) return null;

        float? farthest = null;
        foreach (var area in areas)
        {
            if (area == null) continue;

            var icon = frame.InverseTransformPoint(area.transform.position + new Vector3(0f, 0f, -1f)).z;
            if (farthest == null || icon > farthest.Value) farthest = icon;
        }

        return farthest;
    }

    private static List<(int From, int To)> Links(List<Vent> vents)
    {
        var rankById = new Dictionary<int, int>();
        for (var i = 0; i < vents.Count; i++) rankById[vents[i].Id] = i;

        var links = new List<(int From, int To)>();
        for (var i = 0; i < vents.Count; i++)
        {
            foreach (var exit in new[] { vents[i].Left, vents[i].Right, vents[i].Center })
            {
                if (exit != null && rankById.TryGetValue(exit.Id, out var rank)) links.Add((i, rank));
            }
        }

        return links;
    }

    private static (string Name, Color Color) ColorOf(int group) =>
        group == VentGroups.Alone ? AloneColor : Palette[group % Palette.Length];

    // Symbole de secours de ce réseau, gardé d'une ouverture à l'autre ; nul si la version n'en a pas.
    private static Sprite? SpriteFor(int group)
    {
        var key = group == VentGroups.Alone ? VentGroups.Alone : group % Palette.Length;
        if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;

        sprite = Visuals.VentSymbol(ColorOf(group).Color);
        if (sprite != null) Sprites[key] = sprite;
        return sprite;
    }

    // Attend l'image de l'évent du jeu, deux fois par seconde, tant que cette carte reste ouverte ;
    // puis refait l'affichage.
    private static IEnumerator CoRetry(MapBehaviour map, MapOptions? opts)
    {
        _retrying = true;
        try
        {
            while (SkeldVentSprite.Sprite == null)
            {
                yield return new WaitForSeconds(RetrySeconds);
                if (map == null || !map.IsOpen || ShipStatus.Instance == null) yield break;
            }
        }
        finally
        {
            _retrying = false;
        }

        if (map != null && map.IsOpen) Postfix(map, opts!);
    }

    private static string Describe(List<Vent> vents, int[] groups, VentMapVisibility setting, bool impostor, VentMapView view, string symbol)
    {
        var log = new StringBuilder(
            $"Évents sur la carte : {vents.Count} évents affichés sur la {VentMapRules.Name(view)} " +
            $"(réglage {setting}, joueur {(impostor ? "imposteur" : "pas imposteur")}).\n  symbole : {symbol}\n");
        foreach (var group in groups.Distinct().OrderBy(group => group == VentGroups.Alone ? int.MaxValue : group))
        {
            var names = Enumerable.Range(0, vents.Count).Where(i => groups[i] == group).Select(i => vents[i].name).ToList();
            var label = group == VentGroups.Alone ? "sans lien" : $"réseau {group + 1}";
            log.Append($"  {ColorOf(group).Name} ({label}, {names.Count} évents) : {string.Join(", ", names)}\n");
        }

        // De quoi redessiner le schéma du réseau d'après le journal seul.
        log.Append("  position et sorties de chaque évent (gauche, droite, centre) :\n");
        foreach (var vent in vents)
        {
            var position = vent.transform.position;
            log.Append(string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "    {0} ({1:0.#}, {2:0.#}) : {3}, {4}, {5}\n",
                vent.name, position.x, position.y, NameOf(vent.Left), NameOf(vent.Right), NameOf(vent.Center)));
        }

        return log.ToString().TrimEnd();
    }

    private static string NameOf(Vent? vent) => vent != null ? vent.name : "aucun";

    /// <summary>N'écrit que si quelque chose a changé depuis la dernière ouverture de la carte.</summary>
    private static void Journal(string text)
    {
        if (text == _lastJournal) return;
        _lastJournal = text;
        ProjetMogusPlugin.Logger.LogInfo(text);
    }
}
