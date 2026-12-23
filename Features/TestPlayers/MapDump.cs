using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using HarmonyLib;
using MiraAPI.GameOptions;
using Reactor.Utilities;
using UnityEngine;

namespace ProjetMogus.Features.TestPlayers;

/// <summary>
/// Outil de développement « Relevé de la carte dans un fichier » : à chaque début de partie,
/// chez l'hôte et si l'option est cochée, écrit la description de la carte (point d'apparition,
/// salles, toutes les tâches possibles de la carte avec leurs consoles et étapes, consoles,
/// objets utilisables, évents, hiérarchie, carte du joueur et compteurs par salle de la table
/// d'administration, jumelles de The Fungle) dans
/// « ProjetMogus-carte-&lt;carte&gt;.txt », au dossier de configuration de BepInEx. Sert à
/// préparer un rééquilibrage de carte sans pouvoir ouvrir ses fichiers hors du jeu. Outil de
/// lecture seule : il ne change rien à la partie. Chaque partie du relevé a son propre try :
/// une erreur est écrite dans le fichier et la suite est relevée quand même.
/// </summary>
[HarmonyPatch]
public static class MapDump
{
    // Laisse la carte finir de s'installer (salles, évents ajoutés par le mod, joueurs placés).
    private const float Delay = 2f;

    // Composants « utilisables » ou propres à une carte, relevés en plus des consoles de tâche.
    private static readonly Regex Interesting = new(
        "Binocular|Surveillance|Security|Vitals|Admin|Zipline|Ladder|Door|Mushroom|Spore|Telescope|Camera|Platform|Elevator|Lookout",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    public static void AfterShipStart()
    {
        try
        {
            if (!OptionGroupSingleton<TestPlayerOptions>.Instance.MapDump) return;
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

            ProjetMogusPlugin.Logger.LogInfo($"Relevé de carte : option cochée, relevé dans {Delay:0} s, le temps que la carte soit prête.");
            Coroutines.Start(CoDump());
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Relevé de carte : non lancé : {exception}");
        }
    }

    private static IEnumerator CoDump()
    {
        yield return new WaitForSeconds(Delay);

        try
        {
            var ship = ShipStatus.Instance;
            if (ship == null)
            {
                ProjetMogusPlugin.Logger.LogWarning("Relevé de carte : plus de carte au moment du relevé (partie finie ?) ; rien d'écrit.");
                yield break;
            }

            string? mapName = null;
            int mapId = -1;
            try
            {
                mapId = GameOptionsManager.Instance.CurrentGameOptions.MapId;
                mapName = ((MapNames)mapId).ToString();
            }
            catch (Exception)
            {
                // Le nom de l'objet de la carte sert alors pour le fichier.
            }

            var text = new StringBuilder();
            text.Append($"Relevé de carte ProjetMogus, {DateTime.Now:yyyy-MM-dd HH:mm:ss}. Positions dans le monde, deux décimales.\n");
            Section(text, "1. Carte et points d'apparition", () => WriteMap(text, ship, mapId, mapName));
            Section(text, "2. Salles", () => WriteRooms(text, ship));
            Section(text, "3. Tâches", () => WriteTasks(text, ship));
            Section(text, "3 bis. Chaque tâche possible et ses consoles (étapes, positions, salles)", () => WriteTaskConsoles(text, ship));
            Section(text, "4. Consoles de tâche", () => WriteConsoles(text, ship));
            Section(text, "5. Objets utilisables et propres à la carte (hors consoles de tâche)", () => WriteUsables(text, ship));
            Section(text, "6. Évents", () => WriteVents(text, ship));
            Section(text, "7. Hiérarchie de la carte (deux premiers niveaux)", () => WriteHierarchy(text, ship));
            Section(text, "8. Carte du joueur et table d'administration (compteurs par salle)", () => WriteAdminMap(text, ship));
            Section(text, "8 bis. Images de la carte du joueur (de quoi elle est faite, lisible ou non)", () => WriteMapImages(text, ship));
            Section(text, "9. Jumelles (The Fungle)", () => WriteBinoculars(text, ship));

            var path = Path.Combine(BepInEx.Paths.ConfigPath, MapDumpRules.FileName(mapName, ship.name));
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
            ProjetMogusPlugin.Logger.LogInfo($"Relevé de carte : {mapName ?? ship.name} relevée dans « {path} » ({text.Length} caractères).");
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Relevé de carte : fichier non écrit : {exception}");
        }
    }

    private static void Section(StringBuilder text, string title, Action write)
    {
        text.Append($"\n===== {title} =====\n");
        try
        {
            write();
        }
        catch (Exception exception)
        {
            text.Append($"  ERREUR dans cette partie du relevé : {exception}\n");
            ProjetMogusPlugin.Logger.LogWarning($"Relevé de carte : partie « {title} » en erreur, la suite est relevée quand même : {exception.Message}");
        }
    }

    // ---- 1. Carte --------------------------------------------------------------------------

    private static void WriteMap(StringBuilder text, ShipStatus ship, int mapId, string? mapName)
    {
        text.Append($"  carte : {mapName ?? "?"} (identifiant {mapId}), objet « {ship.name} », classe {ClassOf(ship)}, type {ship.Type}\n");
        text.Append($"  apparition initiale : centre {Format(ship.InitialSpawnCenter)}, rayon {Format(ship.SpawnRadius)}\n");
        text.Append($"  apparition après réunion : centre {Format(ship.MeetingSpawnCenter)}, second centre {Format(ship.MeetingSpawnCenter2)}\n");
        text.Append($"  échelle de la carte (MapScale) : {Format(ship.MapScale)} ; lumière min {Format(ship.MinLightRadius)}, max {Format(ship.MaxLightRadius)}\n");

        if (ship.DummyLocations != null)
        {
            var dummies = new List<string>();
            foreach (var location in ship.DummyLocations)
            {
                if (location != null) dummies.Add($"{location.name} {Format(location.position)}");
            }

            text.Append($"  emplacements des mannequins (DummyLocations) : {dummies.Count} : {string.Join(" ; ", dummies)}\n");
        }

        if (ship.EmergencyButton != null)
        {
            text.Append($"  bouton d'urgence : « {ship.EmergencyButton.name} » {Format(ship.EmergencyButton.transform.position)}\n");
        }

        var fungle = ship.TryCast<FungleShipStatus>();
        if (fungle != null)
        {
            text.Append($"  The Fungle : dernière position des jumelles (LastBinocularPos) {Format(fungle.LastBinocularPos)}, " +
                $"tyrolienne « {(fungle.Zipline != null ? fungle.Zipline.name : "aucune")} »" +
                (fungle.Zipline != null ? $" {Format(fungle.Zipline.transform.position)}" : string.Empty) + "\n");
        }
    }

    // ---- 2. Salles -------------------------------------------------------------------------

    private static void WriteRooms(StringBuilder text, ShipStatus ship)
    {
        var rooms = ship.AllRooms;
        var fast = ship.FastRooms;
        text.Append($"  AllRooms : {(rooms != null ? rooms.Length : 0)} salle(s) ; FastRooms : {(fast != null ? fast.Count : 0)} entrée(s)\n");
        if (rooms == null) return;

        foreach (var room in rooms)
        {
            if (room == null) continue;

            var area = room.roomArea;
            var zone = area != null
                ? $"zone centre {Format(area.bounds.center)} taille {Format(area.bounds.size)} ({ClassOf(area)})"
                : "sans zone";
            var inFast = fast != null && fast.ContainsKey(room.RoomId);
            text.Append(
                $"  {room.RoomId} « {RoomName(room.RoomId)} » : objet « {room.name} » {Format(room.transform.position)}, {zone}" +
                $"{(inFast ? string.Empty : ", absente de FastRooms")}{(room.survCamera != null ? $", caméra « {room.survCamera.name} »" : string.Empty)}, classe {ClassOf(room)}\n");
        }
    }

    // ---- 3. Tâches -------------------------------------------------------------------------

    private static void WriteTasks(StringBuilder text, ShipStatus ship)
    {
        WriteTaskList(text, "communes (CommonTasks)", ship.CommonTasks);
        WriteTaskList(text, "courtes (ShortTasks)", ship.ShortTasks);
        WriteTaskList(text, "longues (LongTasks)", ship.LongTasks);

        // Tâches spéciales : sabotages et réparations, sans étapes de NormalPlayerTask.
        var special = ship.SpecialTasks;
        text.Append($"  -- spéciales (SpecialTasks) : {(special != null ? special.Length : 0)}\n");
        if (special == null) return;

        foreach (var task in special)
        {
            if (task == null) continue;

            text.Append($"    « {task.name} » type {task.TaskType}, départ {task.StartAt}, classe {ClassOf(task)}, mini-jeu {MinigameOf(task.MinigamePrefab)}\n");
        }
    }

    private static void WriteTaskList(StringBuilder text, string label, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>? tasks)
    {
        text.Append($"  -- {label} : {(tasks != null ? tasks.Length : 0)}\n");
        if (tasks == null) return;

        var index = 0;
        foreach (var task in tasks)
        {
            if (task == null)
            {
                index++;
                continue;
            }

            text.Append(
                $"    [{index}] « {task.name} » type {task.TaskType} « {TaskName(task.TaskType)} », départ {task.StartAt} « {RoomName(task.StartAt)} », " +
                $"étapes {task.MaxStep}, durée {task.Length}, étape affichée {YesNo(task.ShowTaskStep)}, minuteur affiché {YesNo(task.ShowTaskTimer)}, " +
                $"minuteur {task.TimerStarted}, classe {ClassOf(task)}, mini-jeu {MinigameOf(task.MinigamePrefab)}\n");
            index++;
        }
    }

    // ---- 4. Consoles -----------------------------------------------------------------------

    private static void WriteConsoles(StringBuilder text, ShipStatus ship)
    {
        var listed = new HashSet<int>();
        var consoles = ship.AllConsoles;
        text.Append($"  AllConsoles : {(consoles != null ? consoles.Length : 0)}\n");
        if (consoles != null)
        {
            foreach (var console in consoles)
            {
                if (console == null) continue;

                listed.Add(console.GetInstanceID());
                WriteConsole(text, ship, console);
            }
        }

        // Consoles présentes dans la carte mais absentes de la liste du jeu.
        var extra = 0;
        foreach (var console in ship.GetComponentsInChildren<Console>(true))
        {
            if (console == null || listed.Contains(console.GetInstanceID())) continue;

            if (extra++ == 0) text.Append("  -- consoles trouvées dans la carte mais absentes de AllConsoles :\n");
            WriteConsole(text, ship, console);
        }
    }

    private static void WriteConsole(StringBuilder text, ShipStatus ship, Console console)
    {
        var types = new List<string>();
        if (console.TaskTypes != null)
        {
            foreach (var type in console.TaskTypes) types.Add(type.ToString());
        }

        text.Append(
            $"    « {console.name} » {Format(console.transform.position)}, salle {console.Room} « {RoomName(console.Room)} », " +
            $"tâches [{string.Join(", ", types)}], identifiant {console.ConsoleId}, imposteurs {YesNo(console.AllowImpostor)}, " +
            $"distance {Format(console.usableDistance)}, par-dessous seulement {YesNo(console.onlyFromBelow)}, murs {YesNo(console.checkWalls)}, " +
            $"fantômes ignorés {YesNo(console.GhostsIgnored)}, classe {ClassOf(console)}, chemin {PathOf(console.transform, ship.transform)}\n");
    }

    // ---- 5. Objets utilisables -------------------------------------------------------------

    private static void WriteUsables(StringBuilder text, ShipStatus ship)
    {
        var seen = new HashSet<int>();
        var count = 0;
        foreach (var behaviour in ship.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour == null || !seen.Add(behaviour.GetInstanceID())) continue;

            var type = ClassOf(behaviour);
            var system = behaviour.TryCast<SystemConsole>();
            var map = behaviour.TryCast<MapConsole>();
            if (system == null && map == null && !Interesting.IsMatch(type)) continue;

            count++;
            var line = $"  {type} « {behaviour.name} » {Format(behaviour.transform.position)}, actif {YesNo(behaviour.gameObject.activeInHierarchy)}, chemin {PathOf(behaviour.transform, ship.transform)}";
            if (system != null)
            {
                line += $", mini-jeu {MinigameOf(system.MinigamePrefab)}, distance {Format(system.usableDistance)}, partie libre seulement {YesNo(system.FreeplayOnly)}";
            }
            else if (map != null)
            {
                line += $", distance {Format(map.usableDistance)}";
            }
            else
            {
                line += Details(behaviour);
            }

            text.Append(line + "\n");
        }

        text.Append($"  {count} objet(s) relevé(s).\n");
    }

    // Quelques précisions lisibles sans risque, pour les classes connues.
    private static string Details(MonoBehaviour behaviour)
    {
        var ladder = behaviour.TryCast<Ladder>();
        if (ladder != null)
        {
            return $", échelle n° {ladder.Id}, haut {YesNo(ladder.IsTop)}, destination « {(ladder.Destination != null ? ladder.Destination.name : "aucune")} »";
        }

        var zipline = behaviour.TryCast<ZiplineConsole>();
        if (zipline != null)
        {
            return $", en haut {YesNo(zipline.atTop)}, destination « {(zipline.destination != null ? zipline.destination.name : "aucune")} »" +
                (zipline.destination != null ? $" {Format(zipline.destination.transform.position)}" : string.Empty) + $", distance {Format(zipline.usableDistance)}";
        }

        var mushroom = behaviour.TryCast<Mushroom>();
        if (mushroom != null)
        {
            return $", champignon n° {mushroom.id}, spores toutes les {Format(mushroom.secondsBetweenSporeReleases)} s, actives {Format(mushroom.secondsSporeIsActive)} s";
        }

        var door = behaviour.TryCast<OpenableDoor>();
        if (door != null)
        {
            return $", porte de la salle {door.Room}";
        }

        return string.Empty;
    }

    // ---- 6. Évents -------------------------------------------------------------------------

    private static void WriteVents(StringBuilder text, ShipStatus ship)
    {
        var vents = ship.AllVents;
        text.Append($"  AllVents : {(vents != null ? vents.Length : 0)}\n");
        if (vents == null) return;

        foreach (var vent in vents)
        {
            if (vent == null) continue;

            text.Append(
                $"  n° {vent.Id} « {vent.name} » {Format(vent.transform.position)}, voisins : gauche {VentRef(vent.Left)}, centre {VentRef(vent.Center)}, droite {VentRef(vent.Right)}, " +
                $"chemin {PathOf(vent.transform, ship.transform)}\n");
        }
    }

    private static string VentRef(Vent? vent) => vent != null ? $"n° {vent.Id} « {vent.name} »" : "aucun";

    // ---- 7. Hiérarchie ---------------------------------------------------------------------

    private static void WriteHierarchy(StringBuilder text, ShipStatus ship)
    {
        var root = ship.transform;
        text.Append($"  « {root.name} » {Format(root.position)}, {root.childCount} enfant(s)\n");
        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (child == null) continue;

            text.Append($"    « {child.name} » {Format(child.position)}, {child.childCount} enfant(s){(child.gameObject.activeSelf ? string.Empty : ", inactif")}\n");
            for (var j = 0; j < child.childCount; j++)
            {
                var grandChild = child.GetChild(j);
                if (grandChild == null) continue;

                text.Append($"      « {grandChild.name} » {Format(grandChild.position)}, {grandChild.childCount} enfant(s){(grandChild.gameObject.activeSelf ? string.Empty : ", inactif")}\n");
            }
        }
    }

    // ---- 3 bis. Tâches et consoles ---------------------------------------------------------

    // La carte (ShipStatus) porte la définition de TOUTES ses tâches possibles, quels que soient
    // les réglages de la partie : le jeu y tire celles qu'il distribue. On les relève toutes,
    // chacune avec les consoles qui la servent (TaskTypes) et les étapes que chaque console
    // accepte (ValidTasks).
    private static void WriteTaskConsoles(StringBuilder text, ShipStatus ship)
    {
        text.Append("  Liste tirée de la carte elle-même : toutes les tâches possibles, pas seulement celles de cette partie ; aucun réglage de tâches n'est nécessaire.\n");
        var consoles = AllConsoles(ship);
        foreach (var (label, tasks) in new[] { ("commune", ship.CommonTasks), ("courte", ship.ShortTasks), ("longue", ship.LongTasks) })
        {
            if (tasks == null) continue;

            foreach (var task in tasks)
            {
                if (task == null) continue;

                text.Append(
                    $"  [{label}] {task.TaskType} « {TaskName(task.TaskType)} » (objet « {task.name} », classe {ClassOf(task)}) : départ {task.StartAt} « {RoomName(task.StartAt)} », " +
                    $"{task.MaxStep} étape(s), longueur {task.Length}, texte en deux temps {YesNo(task.useMultipleText)} (étapes du premier temps : {task.maxNumStepsStage1})\n");

                var count = 0;
                foreach (var console in consoles)
                {
                    if (!Serves(console, task.TaskType)) continue;

                    count++;
                    text.Append(
                        $"      console « {console.name} » {Format(console.transform.position)}, salle {console.Room} « {RoomName(console.Room)} », identifiant {console.ConsoleId}, " +
                        $"étapes acceptées {Steps(console, task.TaskType)}, actif {YesNo(console.gameObject.activeInHierarchy)}, chemin {PathOf(console.transform, ship.transform)}\n");
                }

                if (count == 0) text.Append("      aucune console trouvée pour cette tâche\n");
            }
        }
    }

    private static List<Console> AllConsoles(ShipStatus ship)
    {
        var list = new List<Console>();
        var seen = new HashSet<int>();
        if (ship.AllConsoles != null)
        {
            foreach (var console in ship.AllConsoles)
            {
                if (console != null && seen.Add(console.GetInstanceID())) list.Add(console);
            }
        }

        foreach (var console in ship.GetComponentsInChildren<Console>(true))
        {
            if (console != null && seen.Add(console.GetInstanceID())) list.Add(console);
        }

        return list;
    }

    private static bool Serves(Console console, TaskTypes type)
    {
        if (console.TaskTypes == null) return false;

        foreach (var t in console.TaskTypes)
        {
            if (t == type) return true;
        }

        return false;
    }

    // Étapes de cette tâche que la console accepte (ValidTasks) ; « toutes » si la console n'en précise pas.
    private static string Steps(Console console, TaskTypes type)
    {
        if (console.ValidTasks == null || console.ValidTasks.Length == 0) return "toutes";

        var steps = new List<string>();
        foreach (var set in console.ValidTasks)
        {
            if (set == null || set.taskType != type) continue;

            var range = set.taskStep;
            steps.Add(range != null ? (range.min == range.max ? $"{range.min}" : $"{range.min} à {range.max}") : "?");
        }

        return steps.Count > 0 ? string.Join(", ", steps) : "toutes (aucune restriction pour ce type)";
    }

    // ---- 8. Carte du joueur et administration ----------------------------------------------

    private static void WriteAdminMap(StringBuilder text, ShipStatus ship)
    {
        // Consoles d'administration (MapConsole), actives ou non.
        var mapConsoles = ship.GetComponentsInChildren<MapConsole>(true);
        text.Append($"  consoles d'administration (MapConsole) dans la carte : {mapConsoles.Length}\n");
        foreach (var console in mapConsoles)
        {
            if (console == null) continue;

            text.Append(
                $"    « {console.name} » {Format(console.transform.position)}, actif {YesNo(console.gameObject.activeInHierarchy)}, distance {Format(console.usableDistance)}, " +
                $"image {(console.Image != null ? console.Image.name : "aucune")}, chemin {PathOf(console.transform, ship.transform)}\n");
        }

        var map = MapBehaviour.Instance != null ? MapBehaviour.Instance : ship.MapPrefab;
        if (map == null)
        {
            text.Append("  carte du joueur : aucune (MapPrefab vide)\n");
            return;
        }

        text.Append(
            $"  carte du joueur : « {map.name} » ({(MapBehaviour.Instance != null ? "déjà ouverte une fois dans la partie" : "modèle de la carte, jamais ouvert")}), " +
            $"MapScale de la carte {Format(ship.MapScale)}\n");

        // Repère de conversion : le jeu place « vous êtes ici » en (position du joueur / MapScale)
        // dans le repère du parent de HerePoint.
        var frame = map.HerePoint != null ? map.HerePoint.transform.parent : null;
        text.Append($"  repère des positions sur la carte : « {(frame != null ? frame.name : map.name)} » (parent de HerePoint)\n");

        var overlay = map.countOverlay;
        if (overlay == null)
        {
            text.Append("  compteurs par salle (countOverlay / MapCountOverlay) : ABSENTS de cette carte\n");
        }
        else
        {
            var areas = overlay.CountAreas;
            text.Append(
                $"  compteurs par salle (MapCountOverlay « {overlay.name} ») : {(areas != null ? areas.Length : 0)} zone(s) (CounterArea), " +
                $"actif {YesNo(overlay.gameObject.activeSelf)}, texte de sabotage {(overlay.SabotageText != null ? "présent" : "absent")}\n");
            if (areas != null)
            {
                foreach (var area in areas)
                {
                    if (area == null) continue;

                    var onMap = frame != null ? (Vector2)frame.InverseTransformPoint(area.transform.position) : (Vector2)area.transform.localPosition;
                    var world = onMap * ship.MapScale;
                    var room = ship.FastRooms != null && ship.FastRooms.ContainsKey(area.RoomType) ? ship.FastRooms[area.RoomType] : null;
                    var zone = room != null && room.roomArea != null
                        ? $"zone comptée « {room.name} » centre {Format(room.roomArea.bounds.center)} taille {Format(room.roomArea.bounds.size)}"
                        : "AUCUNE zone de salle pour ce type (rien à compter)";
                    text.Append(
                        $"    {area.RoomType} « {RoomName(area.RoomType)} » : objet « {area.name} », position sur la carte {Format(onMap)} (soit {Format(world)} dans le monde, estimation), " +
                        $"icônes : décalage {Format(area.XOffset)} / {Format(area.YOffset)}, largeur max {area.MaxWidth}, colonnes {area.MaxColumns}, " +
                        $"réservée au Détective {YesNo(area.DetectiveExclusiveLocation)} ; {zone}\n");
                }
            }
        }

        var infected = map.infectedOverlay;
        if (infected != null)
        {
            var rooms = infected.GetComponentsInChildren<MapRoom>(true);
            text.Append($"  carte de sabotage (InfectedOverlay) : {rooms.Length} salle(s)\n");
            foreach (var room in rooms)
            {
                if (room == null) continue;

                text.Append($"    {room.room} « {RoomName(room.room)} » : objet « {room.name} »\n");
            }
        }

        // Salles sans compteur : une table d'administration ne les montrerait pas.
        if (overlay != null && overlay.CountAreas != null && ship.AllRooms != null)
        {
            var counted = new HashSet<SystemTypes>();
            foreach (var area in overlay.CountAreas)
            {
                if (area != null) counted.Add(area.RoomType);
            }

            var missing = new List<string>();
            foreach (var room in ship.AllRooms)
            {
                if (room != null && room.roomArea != null && !counted.Contains(room.RoomId)) missing.Add($"{room.RoomId} « {RoomName(room.RoomId)} »");
            }

            text.Append($"  salles avec une zone mais sans compteur sur la carte : {(missing.Count > 0 ? string.Join(", ", missing) : "aucune")}\n");
        }
    }

    // ---- 8 bis. Images de la carte du joueur ------------------------------------------------

    // Sert à savoir si la carte peut être recolorée par le code (table d'administration de
    // MIRA HQ par ailes, 23 décembre 2026) : une image ou plusieurs, et si le mod peut les lire.
    private const int MaxMapImages = 80;

    private static void WriteMapImages(StringBuilder text, ShipStatus ship)
    {
        var opened = MapBehaviour.Instance != null;
        var map = opened ? MapBehaviour.Instance : ship.MapPrefab;
        if (map == null)
        {
            text.Append("  carte du joueur : aucune (MapPrefab vide)\n");
            return;
        }

        text.Append(
            $"  carte « {map.name} » ({(opened ? "celle de la partie, déjà ouverte" : "modèle, jamais ouvert : couleurs et états d'origine")}), " +
            $"échelle à l'écran {Format(map.transform.lossyScale)}\n");

        var control = map.ColorControl;
        text.Append($"  teinte de la carte (ColorControl) : {(control != null ? $"« {control.name} », chemin « {PathOf(control.transform, map.transform)} »" : "aucune")}\n");

        var images = map.GetComponentsInChildren<SpriteRenderer>(true);
        text.Append($"  images (SpriteRenderer) : {images.Length}\n");
        var written = 0;
        foreach (var image in images)
        {
            if (image == null) continue;
            if (written++ >= MaxMapImages)
            {
                text.Append("    … liste coupée\n");
                break;
            }

            var sprite = image.sprite;
            var texture = sprite != null ? sprite.texture : null;
            text.Append(
                $"    « {PathOf(image.transform, map.transform)} » : actif {YesNo(image.gameObject.activeInHierarchy)}, dessiné {YesNo(image.enabled)}, " +
                $"position {Format(image.transform.localPosition)}, échelle {Format(image.transform.localScale)}, couleur {FormatColor(image.color)}, ordre {image.sortingOrder}, " +
                (sprite != null
                    ? $"image « {sprite.name} » de {Format(sprite.rect.width)} x {Format(sprite.rect.height)} points à {Format(sprite.pixelsPerUnit)} par unité, soit {Format(sprite.bounds.size)}, "
                    : "sans image, ") +
                (texture != null
                    ? $"texture « {texture.name} » de {texture.width} x {texture.height}, format {texture.format}, lisible {YesNo(texture.isReadable)}, "
                    : "sans texture, ") +
                $"{MaterialOf(image)}\n");
        }

        // Une carte peut aussi être un maillage ; les noms de salle en sont (texte du jeu).
        var meshes = map.GetComponentsInChildren<MeshRenderer>(true);
        text.Append($"  maillages (MeshRenderer, textes compris) : {meshes.Length}\n");
        written = 0;
        foreach (var mesh in meshes)
        {
            if (mesh == null) continue;
            if (written++ >= MaxMapImages)
            {
                text.Append("    … liste coupée\n");
                break;
            }

            var label = mesh.GetComponent<TMPro.TMP_Text>();
            text.Append(
                $"    « {PathOf(mesh.transform, map.transform)} » : actif {YesNo(mesh.gameObject.activeInHierarchy)}, position {Format(mesh.transform.localPosition)}, ordre {mesh.sortingOrder}, " +
                $"{(label != null ? $"texte « {label.text} », " : string.Empty)}{MaterialOf(mesh)}\n");
        }
    }

    private static string MaterialOf(Renderer renderer)
    {
        var material = renderer.sharedMaterial;
        if (material == null) return "sans matériau";

        return $"matériau « {material.name} », shader « {(material.shader != null ? material.shader.name : "aucun")} »";
    }

    private static string FormatColor(Color color) =>
        $"(rouge {Format(color.r)}, vert {Format(color.g)}, bleu {Format(color.b)}, opacité {Format(color.a)})";

    // ---- 9. Jumelles -----------------------------------------------------------------------

    private static void WriteBinoculars(StringBuilder text, ShipStatus ship)
    {
        var fungle = ship.TryCast<FungleShipStatus>();
        text.Append($"  dernière position gardée par le jeu (FungleShipStatus.LastBinocularPos, position locale de la caméra) : " +
            $"{(fungle != null ? Format(fungle.LastBinocularPos) : "sans objet (pas The Fungle)")}\n");

        var found = 0;
        foreach (var console in ship.GetComponentsInChildren<SystemConsole>(true))
        {
            if (console == null || console.MinigamePrefab == null) continue;

            var prefab = console.MinigamePrefab.TryCast<FungleSurveillanceMinigame>();
            if (prefab == null) continue;

            found++;
            text.Append(
                $"  console « {console.name} » {Format(console.transform.position)}, salle {RoomAt(ship, console.transform.position)}, distance d'usage {Format(console.usableDistance)}, " +
                $"par-dessous seulement {YesNo(console.onlyFromBelow)}, actif {YesNo(console.gameObject.activeInHierarchy)}, chemin {PathOf(console.transform, ship.transform)}\n");
            text.Append(
                $"    mini-jeu « {prefab.name} » : taille orthographique de la caméra {Format(prefab.cameraOrthographicSize)}, décalage initial {Format(prefab.initialOffset)}, " +
                $"vitesses clavier {Format(prefab.keyboardMoveSpeed)}, boutons {Format(prefab.buttonMoveSpeed)}, manette {Format(prefab.joystickMoveSpeed)}, " +
                $"téléphone {Format(prefab.mobileJoystickMoveSpeed)}\n");
            if (prefab.viewport != null)
            {
                text.Append($"    écran de la vue « {prefab.viewport.name} » : position locale {Format(prefab.viewport.transform.localPosition)}, échelle {Format(prefab.viewport.transform.localScale)}\n");
            }

            var camera = prefab.securityCamera;
            if (camera == null)
            {
                text.Append("    caméra des jumelles : absente du modèle\n");
                continue;
            }

            text.Append(
                $"    caméra « {camera.name} » : position locale dans le mini-jeu {Format(camera.transform.localPosition)} (parent « {(camera.transform.parent != null ? camera.transform.parent.name : "aucun")} »), " +
                $"couche {camera.gameObject.layer} « {LayerMask.LayerToName(camera.gameObject.layer)} », collisions {YesNo(camera.CollisionsEnabled)}\n");
            foreach (var collider in camera.GetComponentsInChildren<Collider2D>(true))
            {
                if (collider != null) text.Append($"      collision de la caméra : {DescribeCollider(collider)}\n");
            }

            WriteCameraLimits(text, ship, camera.gameObject.layer);
        }

        text.Append($"  {found} console(s) de jumelles.\n");
        text.Append("  Position de départ réelle de la vue : écrite dans le journal à la première ouverture (« Jumelles : première ouverture de la partie »).\n");
    }

    // Les limites de la vue sont les objets solides que la caméra des jumelles heurte : on liste
    // les couches qu'elle peut heurter et les objets de la carte sur ces couches (tronqué si trop).
    private static void WriteCameraLimits(StringBuilder text, ShipStatus ship, int cameraLayer)
    {
        var colliders = ship.GetComponentsInChildren<Collider2D>(true);
        for (var layer = 0; layer < 32; layer++)
        {
            if (Physics2D.GetIgnoreLayerCollision(cameraLayer, layer)) continue;

            var onLayer = new List<Collider2D>();
            foreach (var collider in colliders)
            {
                if (collider != null && collider.gameObject.layer == layer && !collider.isTrigger) onLayer.Add(collider);
            }

            if (onLayer.Count == 0) continue;

            var name = LayerMask.LayerToName(layer);
            text.Append($"    limites possibles : couche {layer} « {name} », {onLayer.Count} objet(s) solide(s) dans la carte");
            if (onLayer.Count > 40)
            {
                text.Append(" (trop pour les lister : murs de la carte, sans doute)\n");
                continue;
            }

            text.Append("\n");
            foreach (var collider in onLayer) text.Append($"      {DescribeCollider(collider)}, chemin {PathOf(collider.transform, ship.transform)}\n");
        }
    }

    private static string DescribeCollider(Collider2D collider)
    {
        var line = $"{ClassOf(collider)} « {collider.name} », déclencheur {YesNo(collider.isTrigger)}, boîte centre {Format(collider.bounds.center)} taille {Format(collider.bounds.size)}";
        var circle = collider.TryCast<CircleCollider2D>();
        if (circle != null) line += $", rayon {Format(circle.radius)}, décalage {Format(circle.offset)}";
        var box = collider.TryCast<BoxCollider2D>();
        if (box != null) line += $", taille {Format(box.size)}, décalage {Format(box.offset)}";
        var edge = collider.TryCast<EdgeCollider2D>();
        if (edge != null) line += $", {edge.pointCount} points";
        var polygon = collider.TryCast<PolygonCollider2D>();
        if (polygon != null) line += $", {polygon.pathCount} tracé(s), {polygon.GetTotalPointCount()} points";
        return line;
    }

    private static string RoomAt(ShipStatus ship, Vector3 position)
    {
        if (ship.AllRooms == null) return "?";

        foreach (var room in ship.AllRooms)
        {
            if (room != null && room.roomArea != null && room.roomArea.OverlapPoint(position)) return $"{room.RoomId} « {RoomName(room.RoomId)} »";
        }

        return "hors de toute salle";
    }

    // ---- Aides -----------------------------------------------------------------------------

    private static string RoomName(SystemTypes room)
    {
        try
        {
            return TranslationController.Instance != null ? TranslationController.Instance.GetString(room) : room.ToString();
        }
        catch (Exception)
        {
            return room.ToString();
        }
    }

    private static string TaskName(TaskTypes task)
    {
        try
        {
            return TranslationController.Instance != null ? TranslationController.Instance.GetString(task) : task.ToString();
        }
        catch (Exception)
        {
            return task.ToString();
        }
    }

    // Vraie classe du composant côté jeu (le type C# vu ici peut n'être que sa classe de base).
    private static string ClassOf(Il2CppSystem.Object? value)
    {
        if (value == null) return "aucune";

        try
        {
            return value.GetIl2CppType().FullName;
        }
        catch (Exception)
        {
            return value.GetType().Name;
        }
    }

    private static string MinigameOf(Minigame? prefab) =>
        prefab != null ? $"{ClassOf(prefab)} (« {prefab.name} »)" : "aucun";

    private static string PathOf(Transform transform, Transform root)
    {
        var parts = new List<string>();
        for (var current = transform; current != null && current != root; current = current.parent) parts.Add(current.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    private static string YesNo(bool value) => value ? "oui" : "non";

    private static string Format(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Format(Vector2 v) => $"({Format(v.x)} ; {Format(v.y)})";

    private static string Format(Vector3 v) => $"({Format(v.x)} ; {Format(v.y)} ; {Format(v.z)})";
}
