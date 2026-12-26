using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using HarmonyLib;
using MiraAPI.GameOptions;
using ProjetMogus.Features.Maps.Settings;
using ProjetMogus.Ui;
using UnityEngine;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>
/// Table d'administration de MIRA HQ par ailes (réglage « Table d'administration par ailes »,
/// coché par défaut). Tout se passe chez le joueur qui regarde la table : aucun message réseau.
/// </summary>
/// <remarks>
/// Le compte : chaque joueur vivant (et chaque cadavre, si le jeu les compte) est rangé dans une
/// aile d'après sa place, salles et couloirs compris ; seul le couloir en Y, entre ses trois
/// capteurs, n'est pas montré (<see cref="MiraAdminRules"/>). Le jeu continue de compter salle
/// par salle ; juste après lui, ses treize compteurs sont vidés, sauf un par aile, déplacé au
/// milieu de l'aile, qui montre le total avec les personnages du jeu.
/// La couleur : l'image de la carte du jeu est découpée chez le joueur en quatre copies, une par
/// aile et une pour le couloir en Y, montrées à la place de l'image d'origine. Chaque aile est
/// teintée à la couleur de son capteur ; le Y reste gris entre ses limites dessinées (le bas
/// d'Office et d'Admin, et le coin d'entrée de chaque jambe). Aucun fichier d'image n'est créé
/// ni distribué. Pendant un sabotage des
/// communications, l'image d'origine revient : le brouillage du jeu reste tel quel.
/// En cas d'échec, la table du jeu est gardée et le journal dit pourquoi.
/// </remarks>
[HarmonyPatch]
public static class MiraAdminView
{
    private const float CountEvery = 0.1f;
    private const string PartName = "ProjetMogusAile";

    private static readonly Dictionary<MiraWing, CounterArea> Hosts = new();
    private static readonly Dictionary<IntPtr, MiraWing> HostWings = new();
    // Places gardées dans le repère du parent des compteurs, jamais dans le monde : la carte suit
    // la caméra, une place gardée dans le monde devient fausse dès que le joueur a bougé (groupes
    // du nord et de l'est décalés vers le bas, vu le 23 décembre 2026).
    private static readonly Dictionary<MiraWing, Vector3> HostHomes = new();
    private static readonly Dictionary<MiraWing, Vector3> HostPlaces = new();
    private static readonly List<(PlainShipRoom Room, string Name)> Zones = new();
    private static readonly Dictionary<MiraWing, int> Totals = new();
    private static readonly Dictionary<MiraWing, SpriteRenderer> Parts = new();

    private static IntPtr _map;
    private static bool _ready;
    private static bool _failed;
    private static MiraSensors _sensors;
    private static float _nextCount;
    private static bool _logOpening;
    private static SpriteRenderer? _background;

    // Les copies de l'image servent d'une partie à l'autre : la carte du jeu ne change pas.
    private static Sprite[]? _sprites;
    private static string _spritesOf = string.Empty;

    /// <summary>Vrai sur MIRA HQ quand le réglage est coché.</summary>
    public static bool IsActive =>
        MapKind.IsMira(ShipStatus.Instance) && OptionGroupSingleton<MiraSettings>.Instance.AdminByWings;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Show))]
    public static void AfterShow(MapBehaviour __instance, MapOptions opts)
    {
        try
        {
            var table = opts != null && opts.Mode == MapOptions.Modes.CountOverlay;
            if (!table || !IsActive)
            {
                // Carte normale ou de sabotage : l'image d'origine, à la couleur que le jeu lui donne.
                if (__instance.Pointer == _map) ShowParts(false);
                return;
            }

            SetUp(__instance);
            _logOpening = true;
            _nextCount = 0f;
        }
        catch (Exception exception)
        {
            Fail($"erreur à l'ouverture : {exception}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MapCountOverlay), nameof(MapCountOverlay.Update))]
    public static void AfterCount(MapCountOverlay __instance)
    {
        if (!_ready || _failed) return;

        try
        {
            var map = MapBehaviour.Instance;
            if (map == null || map.Pointer != _map || map.countOverlay == null || map.countOverlay.Pointer != __instance.Pointer) return;
            if (!IsActive) return;

            // Sabotage des communications : le jeu a vidé ses compteurs et brouille l'écran.
            var sabotaged = __instance.isSab;
            ShowParts(!sabotaged);
            if (sabotaged) return;

            if (Time.time >= _nextCount)
            {
                _nextCount = Time.time + CountEvery;
                Count(__instance);
            }

            var areas = __instance.CountAreas;
            if (areas == null) return;

            foreach (var area in areas)
            {
                if (area == null) continue;

                var host = HostWings.TryGetValue(area.Pointer, out var wing);
                var wanted = host && Totals.TryGetValue(wing, out var total) ? total : 0;

                // Le jeu pose la première rangée sur le compteur et empile les suivantes au-dessus :
                // le compteur descend d'autant pour que le groupe reste centré sur sa place. Le jeu
                // range aussi ce compteur lui-même, avec son propre compte de salle : les personnages
                // déjà posés suivent donc le compteur quand il bouge.
                if (host && HostPlaces.TryGetValue(wing, out var place) && area.transform.parent != null)
                {
                    var target = area.transform.parent.TransformPoint(place) - new Vector3(0f, MiraAdminRules.GroupDrop(wanted, area.MaxWidth, area.YOffset), 0f);
                    var shift = target - area.transform.position;
                    if (shift.sqrMagnitude > 0.000001f)
                    {
                        area.transform.position = target;
                        if (area.myIcons != null)
                        {
                            foreach (var icon in area.myIcons)
                            {
                                if (icon != null) icon.transform.position += shift;
                            }
                        }
                    }
                }

                if (area.myIcons == null || area.myIcons.Count != wanted) area.UpdateCount(wanted);
            }
        }
        catch (Exception exception)
        {
            Fail($"erreur pendant le compte : {exception}");
        }
    }

    // ---- Mise en place, une fois par partie ---------------------------------------------------

    // Pas « Prepare » : dans une classe de patchs, Harmony appelle lui-même toute méthode de ce
    // nom au chargement du mod, et une erreur dedans empêche le mod entier de se charger
    // (vu le 23 décembre 2026 ; un test garde ce nom et « Cleanup » hors des classes de patchs).
    private static void SetUp(MapBehaviour map)
    {
        if (map.Pointer == _map && (_ready || _failed)) return;

        _map = map.Pointer;
        _ready = false;
        _failed = false;
        _background = null;
        Hosts.Clear();
        HostWings.Clear();
        HostHomes.Clear();
        HostPlaces.Clear();
        Zones.Clear();
        Parts.Clear();
        Totals.Clear();

        var ship = ShipStatus.Instance;
        var overlay = map.countOverlay;
        if (ship == null || overlay == null || overlay.CountAreas == null)
        {
            Fail("compteurs de la table introuvables");
            return;
        }

        var found = new List<(float X, float Y)>();
        foreach (var logger in ship.GetComponentsInChildren<SecurityLogger>(true))
        {
            if (logger != null) found.Add((logger.transform.position.x, logger.transform.position.y));
        }

        if (!MiraAdminRules.TrySensors(found, out _sensors))
        {
            Fail($"{found.Count} capteur(s) du journal des portes trouvé(s) au lieu de 3");
            return;
        }

        if (ship.AllRooms != null)
        {
            foreach (var room in ship.AllRooms)
            {
                if (room != null && room.roomArea != null) Zones.Add((room, room.RoomId.ToString()));
            }
        }

        // Un compteur du jeu par aile sert au groupe de l'aile.
        foreach (var area in overlay.CountAreas)
        {
            if (area == null) continue;

            var wing = MiraAdminRules.WingOfRoom(area.RoomType.ToString());
            if (wing == MiraWing.None) continue;

            // Le premier compteur de l'aile à cinq personnages par rangée (l'Infirmerie n'en a que trois).
            if (!Hosts.ContainsKey(wing) || (Hosts[wing].MaxWidth < 5 && area.MaxWidth >= 5)) Hosts[wing] = area;
        }

        // Du monde à la carte : le repère de « vous êtes ici », à l'échelle du jeu (MapScale).
        var frame = map.HerePoint != null ? map.HerePoint.transform.parent : map.transform;
        var scale = ship.MapScale;
        if (scale <= 0f)
        {
            Fail("échelle de la carte nulle");
            return;
        }

        var moved = new StringBuilder();
        foreach (var wing in MiraAdminRules.Wings)
        {
            if (!Hosts.TryGetValue(wing, out var host))
            {
                Fail($"aucun compteur du jeu pour l'aile {MiraAdminRules.Name(wing)}");
                return;
            }

            var parent = host.transform.parent;
            if (parent == null)
            {
                Fail($"compteur « {host.name} » sans parent");
                return;
            }

            var spot = MiraAdminRules.GroupPlace(wing);
            var place = parent.InverseTransformPoint(frame.TransformPoint(new Vector3(spot.X / scale, spot.Y / scale, 0f)));
            place.z = host.transform.localPosition.z;
            HostHomes[wing] = host.transform.localPosition;
            HostWings[host.Pointer] = wing;
            HostPlaces[wing] = place;
            host.transform.localPosition = place;
            moved.Append($" {MiraAdminRules.Name(wing)} : compteur « {host.name} », en ({spot.X:0.0} ; {spot.Y:0.0}) dans le monde ;");
        }

        _ready = true;
        ProjetMogusPlugin.Logger.LogInfo(
            "Table d'administration de MIRA HQ par ailes : un groupe par aile, à sa place mesurée sur le dessin de la carte, centré en hauteur quel que soit son nombre de rangées ;" + moved +
            $" capteurs nord ({_sensors.North.X:0.00} ; {_sensors.North.Y:0.00}), sud-ouest ({_sensors.West.X:0.00} ; {_sensors.West.Y:0.00}), " +
            $"sud-est ({_sensors.East.X:0.00} ; {_sensors.East.Y:0.00}), carrefour du Y ({_sensors.Fork.X:0.00} ; {_sensors.Fork.Y:0.00}) ; " +
            $"{Zones.Count} zone(s) de salle. Couloirs des ailes comptés, couloir en Y non montré.");

        try
        {
            PrepareColors(map, ship);
        }
        catch (Exception exception)
        {
            Parts.Clear();
            ProjetMogusPlugin.Logger.LogWarning($"Table d'administration de MIRA HQ par ailes : carte non recolorée, elle garde la couleur du jeu ; les groupes par aile restent : {exception}");
        }
    }

    // ---- Compte -------------------------------------------------------------------------------

    private static void Count(MapCountOverlay overlay)
    {
        Totals[MiraWing.None] = 0;
        foreach (var wing in MiraAdminRules.Wings) Totals[wing] = 0;

        var detail = _logOpening ? new StringBuilder() : null;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null || player.Data.Disconnected || player.Data.IsDead) continue;

            // Le pseudo ne sert qu'à la ligne de journal de l'ouverture : lu seulement pour elle.
            Add(player.GetTruePosition(), detail != null ? player.Data.PlayerName : string.Empty, detail);
        }

        // Même règle que la table du jeu pour les cadavres. Relevé commun des corps (quatre fois
        // par seconde au plus) au lieu d'une recherche dans toute la scène à chaque compte.
        var bodies = overlay.includeDeadBodies;
        if (bodies)
        {
            foreach (var body in Roles.Corpses.Current())
            {
                if (body != null) Add(body.transform.position, "cadavre", detail);
            }
        }

        if (detail == null) return;

        _logOpening = false;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Table d'administration de MIRA HQ par ailes, à l'ouverture : {MiraAdminRules.Describe(Totals)} ; " +
            $"cadavres comptés : {(bodies ? "oui" : "non")}, comme la table du jeu. Détail :{detail}");
    }

    private static void Add(Vector2 position, string who, StringBuilder? detail)
    {
        // Une salle comptée l'emporte sur un couloir dont la zone la recouvrirait.
        string? room = null;
        string? other = null;
        foreach (var (zone, name) in Zones)
        {
            if (zone == null || zone.roomArea == null || !zone.roomArea.OverlapPoint(position)) continue;

            if (MiraAdminRules.WingOfRoom(name) != MiraWing.None)
            {
                room = name;
                break;
            }

            other ??= name;
        }

        var wing = MiraAdminRules.WingOf(room, position.x, position.y, _sensors);
        Totals[wing] = (Totals.TryGetValue(wing, out var count) ? count : 0) + 1;

        detail?.Append(
            $" {who} en ({position.x:0.0} ; {position.y:0.0}), {(room != null ? $"salle {room}" : other != null ? $"couloir ({other})" : "hors de toute zone")} : " +
            $"{(wing == MiraWing.None ? "dans le Y, pas montré" : MiraAdminRules.Name(wing))} ;");
    }

    // ---- Couleurs -----------------------------------------------------------------------------

    private static void PrepareColors(MapBehaviour map, ShipStatus ship)
    {
        var control = map.ColorControl;
        var background = control != null ? control.GetComponent<SpriteRenderer>() : null;
        var sprite = background != null ? background.sprite : null;
        if (background == null || sprite == null)
        {
            ProjetMogusPlugin.Logger.LogWarning(
                "Table d'administration de MIRA HQ par ailes : l'image de la carte n'est pas une image simple (aucune image sous la teinte de la carte) ; " +
                "elle garde la couleur du jeu, les groupes par aile restent. Le relevé de la carte, partie 8 bis, dit de quoi elle est faite.");
            return;
        }

        var key = $"{sprite.name} {sprite.rect.width}x{sprite.rect.height}";
        if (_sprites == null || _sprites.Length != MiraAdminRules.ColorParts.Length || _spritesOf != key || Array.Exists(_sprites, made => made == null))
        {
            var made = Cut(map, ship, background, sprite);
            if (made == null) return;

            _sprites = made;
            _spritesOf = key;
        }

        _background = background;
        for (var index = 0; index < MiraAdminRules.ColorParts.Length; index++)
        {
            var part = new GameObject(PartName + (index + 1)) { layer = background.gameObject.layer };
            part.transform.SetParent(background.transform.parent, false);
            part.transform.localPosition = background.transform.localPosition;
            part.transform.localRotation = background.transform.localRotation;
            part.transform.localScale = background.transform.localScale;

            var renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprites[index];
            renderer.sharedMaterial = background.sharedMaterial;
            renderer.sortingLayerID = background.sortingLayerID;
            renderer.sortingOrder = background.sortingOrder;
            renderer.flipX = background.flipX;
            renderer.flipY = background.flipY;
            renderer.maskInteraction = background.maskInteraction;
            part.SetActive(false);
            Parts[MiraAdminRules.ColorParts[index]] = renderer;
        }
    }

    /// <summary>Découpe l'image de la carte en une copie par aile, plus une pour le couloir en Y ; nul si elle ne se laisse pas copier.</summary>
    private static Sprite[]? Cut(MapBehaviour map, ShipStatus ship, SpriteRenderer background, Sprite sprite)
    {
        // Un point de l'image → sa place sur la carte (repère de « vous êtes ici ») → sa place
        // dans le monde, par la même échelle que le jeu (MapScale).
        var frame = map.HerePoint != null ? map.HerePoint.transform.parent : map.transform;
        var density = sprite.pixelsPerUnit;
        var offset = sprite.textureRectOffset;
        var pivot = sprite.pivot;
        Vector3 OnMap(float column, float line) => frame.InverseTransformPoint(background.transform.TransformPoint(
            new Vector3((column + offset.x - pivot.x) / density, (line + offset.y - pivot.y) / density, 0f)));

        var origin = OnMap(0.5f, 0.5f);
        var stepX = OnMap(1.5f, 0.5f) - origin;
        var stepY = OnMap(0.5f, 1.5f) - origin;
        var scale = ship.MapScale;

        var rooms = new List<(MiraWing Wing, float MinX, float MinY, float MaxX, float MaxY)>();
        foreach (var (zone, name) in Zones)
        {
            var wing = MiraAdminRules.WingOfRoom(name);
            if (wing == MiraWing.None || zone == null || zone.roomArea == null) continue;

            var bounds = zone.roomArea.bounds;
            rooms.Add((wing, bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y));
        }

        var wings = MiraAdminRules.ColorParts;
        var seeds = 0;
        var spread = (ByDrawing: 0, ByDistance: 0);
        var watch = Stopwatch.StartNew();
        var made = GameSpriteCopy.Split(
            sprite,
            wings.Length,
            (width, height, drawn) =>
            {
                // D'abord ce qui est certain : le Y dessiné et l'intérieur des salles.
                var labels = new int[drawn.Length];
                for (var index = 0; index < labels.Length; index++)
                {
                    labels[index] = MiraAdminRules.Unlabelled;
                    if (!drawn[index]) continue;

                    var column = index % width;
                    var line = index / width;
                    var x = (origin.x + (column * stepX.x) + (line * stepY.x)) * scale;
                    var y = (origin.y + (column * stepX.y) + (line * stepY.y)) * scale;
                    labels[index] = MiraAdminRules.Seed(x, y, rooms);
                    if (labels[index] != MiraAdminRules.Unlabelled) seeds++;
                }

                // Puis le reste, de proche en proche : couloirs et contours.
                spread = MiraAdminRules.Spread(width, height, labels, drawn);
                return labels;
            },
            "Aile",
            out var counts,
            out var packed);
        watch.Stop();

        if (made == null)
        {
            ProjetMogusPlugin.Logger.LogWarning(
                $"Table d'administration de MIRA HQ par ailes : image de la carte « {sprite.name} » non copiée ({(packed ? "rangée serrée dans sa planche" : "illisible")}) ; " +
                "elle garde la couleur du jeu, les groupes par aile restent.");
            return null;
        }

        var fork = MiraAdminRules.DrawnFork;
        var north = MiraAdminRules.DrawnNorthEnd;
        var west = MiraAdminRules.DrawnWestEnd;
        var east = MiraAdminRules.DrawnEastEnd;
        ProjetMogusPlugin.Logger.LogInfo(
            $"Table d'administration de MIRA HQ par ailes : image de la carte « {sprite.name} » ({sprite.rect.width:0} x {sprite.rect.height:0} points) découpée en quatre copies en {watch.ElapsedMilliseconds} ms, " +
            $"chez le joueur, sans fichier : nord {counts[0]} points (bleu), ouest {counts[1]} (vert), est {counts[2]} (orange), couloir en Y {counts[3]} (gris). " +
            $"Y dessiné : carrefour ({fork.X:0.00} ; {fork.Y:0.00}), bouts nord ({north.X:0.00} ; {north.Y:0.00}), sud-ouest ({west.X:0.00} ; {west.Y:0.00}), sud-est ({east.X:0.00} ; {east.Y:0.00}), demi-largeur {MiraAdminRules.DrawnHalfWidth:0.0}. " +
            $"{seeds} points certains (Y et intérieur de {rooms.Count} salle(s), en retrait de {MiraAdminRules.SeedInset:0.0}) ; " +
            $"{spread.ByDrawing} points colorés de proche en proche en suivant le dessin (couloirs, contours) ; {spread.ByDistance} autres au plus proche (dessin isolé ou points transparents).");
        return made;
    }

    /// <summary>Montre les copies teintées (trois ailes et le Y gris) à la place de l'image d'origine, ou l'inverse.</summary>
    private static void ShowParts(bool show)
    {
        if (_background == null || Parts.Count == 0) return;

        if (_background.enabled == show) _background.enabled = !show;

        // Le jeu fait battre l'opacité de l'image d'origine : les copies la suivent.
        var opacity = _background.color.a;
        foreach (var (wing, part) in Parts)
        {
            if (part == null) continue;

            if (part.gameObject.activeSelf != show) part.gameObject.SetActive(show);
            if (!show) continue;

            var color = MiraAdminRules.Color(wing);
            part.color = new Color(color.R, color.G, color.B, opacity);
        }
    }

    // ---- Échec : retour à la table du jeu -----------------------------------------------------

    private static void Fail(string why)
    {
        _failed = true;
        _ready = false;
        try
        {
            ShowParts(false);
            foreach (var (wing, host) in Hosts)
            {
                if (host != null && HostHomes.TryGetValue(wing, out var home)) host.transform.localPosition = home;
            }
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogWarning($"Table d'administration de MIRA HQ par ailes : remise en place incomplète : {exception.Message}");
        }

        ProjetMogusPlugin.Logger.LogError($"Table d'administration de MIRA HQ par ailes : abandonnée pour cette partie, la table du jeu est gardée : {why}");
    }
}
