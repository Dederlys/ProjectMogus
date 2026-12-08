using System;
using System.Globalization;
using System.Text;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Modifications de Polus, une option par changement (PolusSettings.Modifications.cs) :
/// signes vitaux au Laboratoire, Wi-Fi et carte de navigation échangés, température froide
/// dehors, réseau d'évents amélioré, compte à rebours sismique réglable. Appliqué chez chaque
/// joueur quand la carte se met en place ; la carte est détruite en fin de partie, il n'y a
/// donc rien à remettre en place.
/// </summary>
/// <remarks>
/// Idées, noms d'objets et emplacements repris de Better Polus de Brybry16 (licence MIT,
/// https://github.com/Brybry16/BetterPolus). Le code est écrit pour ce mod.
/// </remarks>
[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public static class PolusLayout
{
    private const string OfficeScreenName = "ProjetMogusEcranBureau";

    // Emplacements sur la carte (coordonnées du monde).
    private static readonly Vector3 VitalsInLab = new(31.275f, -6.45f, 1f);
    private static readonly Vector3 OfficeScreen = new(26.635f, -15.92f, 1f);
    private static readonly Vector3 WifiInDropship = new(15.975f, 0.084f, 1f);
    private static readonly Vector3 NavInComms = new(11.07f, -15.298f, -0.015f);
    private static readonly Vector3 ColdTempOutside = new(7.772f, -17.103f, -0.017f);

    // Largeur de l'écran ajouté dans le Bureau, par rapport à l'original.
    private const float OfficeScreenWidth = 0.75f;
    // La zone de contact de la console de température est raccourcie de cette hauteur.
    private const float ColdTempColliderTrim = 0.3f;

    public static void Postfix(ShipStatus __instance)
    {
        if (__instance.Type != ShipStatus.MapType.Pb) return;

        var settings = OptionGroupSingleton<PolusSettings>.Instance;
        var log = new StringBuilder("Modifications de Polus :\n");

        Step(log, "Signes vitaux au Laboratoire", settings.VitalsInLab, () => MoveVitals(__instance, log));
        Step(log, "Wi-Fi et carte de navigation échangés", settings.SwapWifiAndNav, () => SwapWifiAndNav(__instance, log));
        Step(log, "Température froide dehors", settings.ColdTempOutside, () => MoveColdTemp(__instance, log));
        Step(log, "Réseau d'évents amélioré", settings.BetterVents, () => LinkVents(__instance, log));
        Step(
            log,
            "Compte à rebours sismique",
            !Mathf.Approximately(settings.SeismicCountdown, PolusSettings.VanillaSeismicCountdown),
            () => SetSeismicCountdown(__instance, settings.SeismicCountdown, log));

        ProjetMogusPlugin.Logger.LogInfo(log.ToString().TrimEnd());
    }

    /// <summary>
    /// Salle à afficher dans la liste des tâches pour une tâche dont la console a été déplacée.
    /// Seul l'affichage change : la tâche garde sa salle d'origine, dont le jeu se sert pour
    /// reconnaître ses consoles.
    /// </summary>
    public static SystemTypes DisplayedRoom(TaskTypes task, SystemTypes room)
    {
        if (ShipStatus.Instance == null || ShipStatus.Instance.Type != ShipStatus.MapType.Pb) return room;

        var settings = OptionGroupSingleton<PolusSettings>.Instance;
        if (settings.SwapWifiAndNav)
        {
            if (task == TaskTypes.RebootWifi) return SystemTypes.Dropship;
            if (task == TaskTypes.ChartCourse) return SystemTypes.Comms;
        }

        // Polus a deux relevés de température : seul celui du Laboratoire (le froid) sort.
        if (settings.ColdTempOutside && task == TaskTypes.RecordTemperature && room == SystemTypes.Laboratory)
        {
            return SystemTypes.Outside;
        }

        return room;
    }

    /// <summary>Applique une modification si son option est activée ; une erreur n'empêche pas les suivantes.</summary>
    private static void Step(StringBuilder log, string name, bool enabled, Action apply)
    {
        if (!enabled)
        {
            log.Append($"  {name} : option éteinte\n");
            return;
        }

        log.Append($"  {name} : option activée\n");
        try
        {
            apply();
        }
        catch (Exception exception)
        {
            log.Append($"    interrompu par une erreur : {exception.Message}\n");
            ProjetMogusPlugin.Logger.LogError($"Modifications de Polus, « {name} » : {exception}");
        }
    }

    private static void MoveVitals(ShipStatus ship, StringBuilder log)
    {
        var vitals = Find<SystemConsole>(ship, "panel_vitals");
        var from = vitals != null ? vitals.transform.position : Vector3.zero;
        if (!Move(vitals, FindRoom(ship, "Science"), VitalsInLab, "console des signes vitaux", log)) return;

        // Le mur du Bureau reste vide là où était la console : on y met une copie de l'écran voisin.
        var screen = Find<Transform>(ship, "dvdscreen");
        if (screen == null)
        {
            log.Append($"    écran du Bureau : « dvdscreen » introuvable, l'ancien emplacement {Format(from)} reste vide\n");
            return;
        }

        var copy = Object.Instantiate(screen.gameObject, screen.parent);
        copy.name = OfficeScreenName;
        copy.transform.position = OfficeScreen;
        var scale = copy.transform.localScale;
        copy.transform.localScale = new Vector3(scale.x * OfficeScreenWidth, scale.y, scale.z);
        log.Append($"    écran du Bureau : copie de « dvdscreen » posée en {Format(OfficeScreen)} à la place de la console\n");
    }

    private static void SwapWifiAndNav(ShipStatus ship, StringBuilder log)
    {
        Move(Find<Console>(ship, "panel_wifi"), FindRoom(ship, "Dropship"), WifiInDropship, "console Wi-Fi", log);

        var nav = Find<Console>(ship, "panel_nav");
        if (Move(nav, FindRoom(ship, "Comms"), NavInComms, "carte de navigation", log))
        {
            // Posée contre un mur de Communications : inutilisable depuis l'autre côté.
            nav!.checkWalls = true;
        }
    }

    private static void MoveColdTemp(ShipStatus ship, StringBuilder log)
    {
        var console = Find<Console>(ship, "panel_tempcold");
        if (!Move(console, FindRoom(ship, "Outside"), ColdTempOutside, "console de température froide", log)) return;

        // Dehors, la console devient un obstacle comme les autres objets posés au sol.
        var box = console!.GetComponent<BoxCollider2D>();
        if (box == null)
        {
            log.Append("    zone de contact : aucune boîte, laissée telle quelle\n");
            return;
        }

        box.isTrigger = false;
        box.size = new Vector2(box.size.x, box.size.y - ColdTempColliderTrim);
        log.Append("    zone de contact : rendue pleine et raccourcie\n");
    }

    private static void LinkVents(ShipStatus ship, StringBuilder log)
    {
        var electricBuilding = Find<Vent>(ship, "ElectricBuildingVent");
        var electrical = Find<Vent>(ship, "ElectricalVent");
        var scienceBuilding = Find<Vent>(ship, "ScienceBuildingVent");
        var storage = Find<Vent>(ship, "StorageVent");

        if (electricBuilding == null || electrical == null)
        {
            log.Append("    Électricité : évent « ElectricBuildingVent » ou « ElectricalVent » introuvable, liens inchangés\n");
        }
        else
        {
            log.Append($"    ElectricBuildingVent : gauche {NameOf(electricBuilding.Left)} -> ElectricalVent\n");
            log.Append($"    ElectricalVent : centre {NameOf(electrical.Center)} -> ElectricBuildingVent\n");
            electricBuilding.Left = electrical;
            electrical.Center = electricBuilding;
        }

        if (scienceBuilding == null || storage == null)
        {
            log.Append("    Laboratoire : évent « ScienceBuildingVent » ou « StorageVent » introuvable, liens inchangés\n");
        }
        else
        {
            log.Append($"    ScienceBuildingVent : gauche {NameOf(scienceBuilding.Left)} -> StorageVent\n");
            log.Append($"    StorageVent : centre {NameOf(storage.Center)} -> ScienceBuildingVent\n");
            scienceBuilding.Left = storage;
            storage.Center = scienceBuilding;
        }
    }

    /// <summary>
    /// Le sabotage sismique de Polus est le système « Laboratoire » ; sa durée est lue quand le
    /// sabotage démarre. C'est l'hôte qui décompte et envoie le temps restant aux autres.
    /// </summary>
    private static void SetSeismicCountdown(ShipStatus ship, float seconds, StringBuilder log)
    {
        if (ship.Systems == null || !ship.Systems.TryGetValue(SystemTypes.Laboratory, out var system) || system == null)
        {
            log.Append("    système sismique introuvable, durée inchangée\n");
            return;
        }

        var reactor = system.TryCast<ReactorSystemType>();
        if (reactor == null)
        {
            log.Append("    le système « Laboratoire » n'est pas un compte à rebours, durée inchangée\n");
            return;
        }

        log.Append($"    durée : {reactor.ReactorDuration.ToString("0.#", CultureInfo.InvariantCulture)} s -> {seconds.ToString("0.#", CultureInfo.InvariantCulture)} s\n");
        reactor.ReactorDuration = seconds;
    }

    private static bool Move(Component? item, Transform? room, Vector3 position, string what, StringBuilder log)
    {
        if (item == null)
        {
            log.Append($"    {what} : objet introuvable, rien de fait\n");
            return false;
        }

        if (room == null)
        {
            log.Append($"    {what} : salle de destination introuvable, rien de fait\n");
            return false;
        }

        var from = item.transform.position;
        item.transform.SetParent(room, true);
        item.transform.position = position;
        log.Append($"    {what} : déplacée de {Format(from)} à {Format(position)}, rattachée à « {room.name} »\n");
        return true;
    }

    /// <summary>Premier composant de ce type porté par un objet de ce nom, sur la carte.</summary>
    private static T? Find<T>(ShipStatus ship, string name) where T : Component
    {
        foreach (var component in ship.GetComponentsInChildren<T>(true))
        {
            if (component != null && component.name == name) return component;
        }

        return null;
    }

    /// <summary>Objet d'une salle : enfant direct de la carte, sinon premier objet de ce nom.</summary>
    private static Transform? FindRoom(ShipStatus ship, string name)
    {
        var direct = ship.transform.Find(name);
        return direct != null ? direct : Find<Transform>(ship, name);
    }

    private static string NameOf(Vent? vent) => vent != null ? vent.name : "aucun";

    private static string Format(Vector3 v) =>
        string.Format(CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", v.x, v.y, v.z);
}

/// <summary>
/// Liste des tâches : affiche la nouvelle salle d'une tâche dont la console a été déplacée
/// sur Polus. La salle n'est changée que le temps d'écrire la ligne, puis remise.
/// </summary>
[HarmonyPatch(typeof(NormalPlayerTask), nameof(NormalPlayerTask.AppendTaskText))]
public static class PolusTaskText
{
    public static void Prefix(NormalPlayerTask __instance, out SystemTypes __state)
    {
        __state = __instance.StartAt;
        var shown = PolusLayout.DisplayedRoom(__instance.TaskType, __state);
        if (shown != __state) __instance.StartAt = shown;
    }

    public static void Postfix(NormalPlayerTask __instance, SystemTypes __state)
    {
        if (__instance.StartAt != __state) __instance.StartAt = __state;
    }
}
