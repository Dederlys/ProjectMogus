using System.Collections;
using System.Globalization;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Settings;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Option « Signes vitaux en Communications » de The Skeld. La console n'existe pas sur cette
/// carte : on copie celle de Polus pour son fonctionnement (mini-jeu, bouton Utiliser, clic),
/// mais pas pour son image. C'est l'écran déjà dessiné sur le bureau de gauche de la salle
/// (image « comms_left_tv » de la carte) qui sert de console et qui s'illumine à l'approche.
/// Fait chez chaque joueur quand la carte se met en place.
/// </summary>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public static class SkeldVitals
{
    private const string ObjectName = "ProjetMogusSignesVitaux";

    // Image de la carte qui dessine l'écran du bureau de gauche (Comms/Ground/comms_left_tv).
    // Tout est placé d'après elle, sans coordonnées en dur : la carte inversée reste couverte.
    private const string ScreenName = "comms_left_tv";

    // D'où le joueur aborde le bureau : depuis l'intérieur de la salle, à hauteur du plateau
    // (un peu sous le centre de l'écran).
    private const float ApproachDistance = 1.2f;
    private const float ApproachHeight = -0.08f;

    // Recul par rapport au bord du bureau, pour que rien ne sépare le joueur de la console.
    private const float AccessMargin = 0.08f;

    public static void Postfix(ShipStatus __instance)
    {
        if (!MapKind.IsSkeld(__instance)) return;
        if (!OptionGroupSingleton<SkeldSettings>.Instance.VitalsInComms) return;

        Coroutines.Start(CoPlace(__instance));
    }

    private static IEnumerator CoPlace(ShipStatus ship)
    {
        yield return PolusAssets.CoLoad();

        // La partie a pu se terminer pendant le chargement.
        if (ship == null) yield break;

        var prefab = PolusAssets.Prefab;
        if (prefab == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Signes vitaux en Communications : pas de modèle de Polus, console non posée.");
            yield break;
        }

        var template = FindVitalsConsole(prefab);
        if (template == null)
        {
            ProjetMogusPlugin.Logger.LogWarning("Signes vitaux en Communications : console de signes vitaux introuvable dans le modèle de Polus.");
            yield break;
        }

        if (ship.transform.Find(ObjectName) != null) yield break;

        var screen = FindScreen(ship);
        if (screen == null)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Signes vitaux en Communications : image « {ScreenName} » introuvable sur la carte, console non posée.");
            yield break;
        }

        var access = FindAccessPoint(ship, screen, out var accessReason);

        var panel = Object.Instantiate(template.gameObject, ship.transform);
        panel.name = ObjectName;
        panel.transform.localScale = template.transform.lossyScale;
        panel.transform.position = new Vector3(access.x, access.y, access.y / 1000f);

        var console = panel.GetComponent<SystemConsole>();
        var outline = console != null && console.Image != null ? console.Image.sharedMaterial : null;

        // L'image de Polus ne doit pas apparaître : seul le fonctionnement est repris.
        foreach (var renderer in panel.GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.enabled = false;
        }

        if (console != null)
        {
            // Un bureau contre un mur de côté s'aborde de côté, pas seulement par en dessous.
            console.onlyFromBelow = false;
            // Le jeu illumine l'image de la console à l'approche : ce sera l'écran du bureau.
            console.Image = screen;
        }

        // Le contour de surbrillance vient de la matière des consoles : on la donne à l'écran.
        if (outline != null) screen.material = new Material(outline);

        var area = FitCollider(panel, access, screen.bounds);

        panel.SetActive(true);

        ProjetMogusPlugin.Logger.LogInfo(
            "Signes vitaux en Communications : console posée.\n" +
            $"  écran qui sert de console : {PathOf(screen.transform)}, centre {Format(screen.bounds.center)}\n" +
            $"  point d'utilisation : {Format(access)} ({accessReason})\n" +
            $"  zone cliquable : {area}\n" +
            $"  surbrillance : {(outline != null ? $"matière « {outline.name} » donnée à l'écran" : "aucune, la console de Polus n'a pas de matière")}\n" +
            $"  fonctionnement copié de Polus : {PathOf(template.transform)}, " +
            $"distance d'utilisation {(console != null ? console.usableDistance.ToString("0.##", CultureInfo.InvariantCulture) : "?")}");
    }

    /// <summary>Console du modèle de Polus dont le mini-jeu est celui des signes vitaux.</summary>
    private static SystemConsole? FindVitalsConsole(GameObject prefab)
    {
        foreach (var console in prefab.GetComponentsInChildren<SystemConsole>(true))
        {
            var minigame = console.MinigamePrefab;
            if (minigame != null && minigame.TryCast<VitalsMinigame>() != null) return console;
        }

        return null;
    }

    /// <summary>
    /// Image de l'écran du bureau de gauche. Comparaison sur le début du nom : la carte
    /// inversée ajoute un suffixe « (1) » à certains objets.
    /// </summary>
    private static SpriteRenderer? FindScreen(ShipStatus ship)
    {
        foreach (var renderer in ship.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer != null && renderer.name.StartsWith(ScreenName, System.StringComparison.Ordinal)) return renderer;
        }

        return null;
    }

    /// <summary>
    /// Point où se tient la console pour le jeu. Le jeu refuse l'utilisation quand un obstacle
    /// sépare le joueur de ce point : on le met donc au bord du bureau, côté salle, et non au
    /// centre de l'écran, qui est derrière le bureau. C'est aussi ce qui empêche d'utiliser la
    /// console à travers le mur.
    /// </summary>
    private static Vector2 FindAccessPoint(ShipStatus ship, SpriteRenderer screen, out string reason)
    {
        Vector2 center = screen.bounds.center;

        // Côté salle : vers le centre de Communications (à droite de l'écran sur la carte normale).
        var side = 1f;
        if (ship.FastRooms != null && ship.FastRooms.TryGetValue(SystemTypes.Comms, out var room) && room != null && room.roomArea != null)
        {
            side = room.roomArea.bounds.center.x >= center.x ? 1f : -1f;
        }

        var target = new Vector2(center.x, center.y + ApproachHeight);
        var start = new Vector2(center.x + side * ApproachDistance, target.y);
        var hit = Physics2D.Linecast(start, target, Constants.ShipOnlyMask);
        if (hit.collider == null)
        {
            reason = "aucun obstacle entre la salle et l'écran";
            return target;
        }

        reason = $"bord de l'obstacle « {hit.collider.name} » rencontré en {Format(hit.point)} en venant de {Format(start)}";
        return new Vector2(hit.point.x + side * AccessMargin, hit.point.y);
    }

    /// <summary>
    /// Zone de contact de la console : elle sert au clic à la souris et à la détection par le
    /// jeu. On la fait couvrir l'écran et le point d'utilisation, sans bloquer le passage.
    /// </summary>
    private static string FitCollider(GameObject panel, Vector2 access, Bounds screen)
    {
        var box = panel.GetComponent<BoxCollider2D>();
        if (box == null) return "pas de boîte sur la console copiée, laissée telle quelle";

        var margin = new Vector2(AccessMargin, AccessMargin);
        var min = Vector2.Min(screen.min, access - margin);
        var max = Vector2.Max(screen.max, access + margin);

        var scale = panel.transform.lossyScale;
        var center = (min + max) / 2f;
        box.isTrigger = true;
        box.offset = new Vector2((center.x - access.x) / scale.x, (center.y - access.y) / scale.y);
        box.size = new Vector2((max.x - min.x) / scale.x, (max.y - min.y) / scale.y);

        return $"de {Format(min)} à {Format(max)}";
    }

    private static string PathOf(Transform transform)
    {
        var path = transform.name;
        for (var parent = transform.parent; parent != null && parent.parent != null; parent = parent.parent)
        {
            path = parent.name + "/" + path;
        }

        return path;
    }

    private static string Format(Vector2 v) =>
        string.Format(CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###})", v.x, v.y);

    private static string Format(Vector3 v) => Format((Vector2)v);
}
