using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProjetMogus.Features.Maps.Layout;

/// <summary>Aile de MIRA HQ, d'après la sortie du couloir en Y qui y mène.</summary>
public enum MiraWing
{
    /// <summary>Dans le Y, entre ses trois capteurs : pas montré sur la table.</summary>
    None,
    North,
    West,
    East,
}

/// <summary>
/// Les trois capteurs du journal des portes, posés aux trois sorties du couloir en Y. Ils sont
/// reconnus par leur place : le plus haut est celui du nord ; des deux autres, le plus à gauche
/// est celui du sud-ouest (aile ouest), l'autre celui du sud-est (aile est).
/// </summary>
public readonly struct MiraSensors
{
    public MiraSensors((float X, float Y) north, (float X, float Y) west, (float X, float Y) east)
    {
        North = north;
        West = west;
        East = east;

        // Carrefour du Y : au milieu des deux pieds, et aussi haut au-dessus d'eux qu'ils sont
        // écartés de ce milieu (jambes à 45°, comme sur la carte du jeu), sans dépasser les
        // trois quarts de la montée vers le capteur du nord.
        var feet = (west.Y + east.Y) / 2f;
        var half = Math.Abs(east.X - west.X) / 2f;
        var rise = Math.Min(half, Math.Max(0f, north.Y - feet) * 0.75f);
        Fork = ((west.X + east.X) / 2f, feet + rise);
    }

    public (float X, float Y) North { get; }

    public (float X, float Y) West { get; }

    public (float X, float Y) East { get; }

    public (float X, float Y) Fork { get; }

    public (float X, float Y) Of(MiraWing wing) => wing switch
    {
        MiraWing.North => North,
        MiraWing.West => West,
        _ => East,
    };
}

/// <summary>
/// Table d'administration de MIRA HQ par ailes (demande de l'utilisateur, 19 et 23 décembre 2026) :
/// au lieu d'un compteur par salle, un groupe de personnages par aile, au milieu de l'aile, et la
/// carte du jeu recolorée par aile aux couleurs du journal des portes. Une aile, ce sont toutes
/// ses salles et tous ses couloirs ; seul le couloir en Y, entre ses trois capteurs, n'est pas
/// montré et reste gris. Règles pures, couvertes par les tests ; l'affichage est dans MiraAdminView.
/// </summary>
public static class MiraAdminRules
{
    public static readonly MiraWing[] Wings = { MiraWing.North, MiraWing.West, MiraWing.East };

    /// <summary>Morceaux de la carte recolorée : les trois ailes, puis le couloir en Y, laissé gris.</summary>
    public static readonly MiraWing[] ColorParts = { MiraWing.North, MiraWing.West, MiraWing.East, MiraWing.None };

    /// <summary>
    /// Marge autour du rectangle d'une salle, dans le monde : le dessin d'une salle sur la carte
    /// déborde un peu de sa zone de jeu, et ce bord doit garder la couleur de la salle. Petite,
    /// pour ne pas mordre sur les jambes du Y qui passent près des Communications et du Stockage.
    /// </summary>
    public const float RoomMargin = 0.2f;

    // Noms des salles tels que le jeu les nomme (SystemTypes). Confirmé par l'utilisateur le
    // 23 décembre 2026, capture de la table à l'appui : Communications et Infirmerie à l'ouest.
    private static readonly Dictionary<string, MiraWing> Rooms = new(StringComparer.Ordinal)
    {
        ["Greenhouse"] = MiraWing.North,
        ["Office"] = MiraWing.North,
        ["Admin"] = MiraWing.North,
        ["Launchpad"] = MiraWing.West,
        ["LockerRoom"] = MiraWing.West,
        ["Decontamination"] = MiraWing.West,
        ["Reactor"] = MiraWing.West,
        ["Laboratory"] = MiraWing.West,
        ["Comms"] = MiraWing.West,
        ["MedBay"] = MiraWing.West,
        ["Storage"] = MiraWing.East,
        ["Cafeteria"] = MiraWing.East,
        ["Balcony"] = MiraWing.East,
    };

    /// <summary>Aile d'une salle ; aucune pour un couloir ou une salle inconnue.</summary>
    public static MiraWing WingOfRoom(string? room) =>
        room != null && Rooms.TryGetValue(room, out var wing) ? wing : MiraWing.None;

    /// <summary>Faux s'il n'y a pas exactement trois capteurs : la table du jeu est alors gardée.</summary>
    public static bool TrySensors(IReadOnlyList<(float X, float Y)> found, out MiraSensors sensors)
    {
        sensors = default;
        if (found == null || found.Count != 3) return false;

        var north = 0;
        for (var index = 1; index < 3; index++)
        {
            if (found[index].Y > found[north].Y) north = index;
        }

        var first = found[(north + 1) % 3];
        var second = found[(north + 2) % 3];
        sensors = first.X <= second.X
            ? new MiraSensors(found[north], first, second)
            : new MiraSensors(found[north], second, first);
        return true;
    }

    /// <summary>
    /// Branche du Y vers laquelle un point se trouve : celle dont la direction, depuis le
    /// carrefour, porte le plus loin vers ce point. Sert à ranger un couloir dans une aile et à
    /// colorer les trois branches du Y.
    /// </summary>
    /// <param name="along">Distance du point au carrefour, mesurée le long de cette branche.</param>
    public static MiraWing Branch(float x, float y, MiraSensors sensors, out float along)
    {
        var best = MiraWing.North;
        along = float.NegativeInfinity;
        foreach (var wing in Wings)
        {
            var distance = Along(x, y, sensors, wing);
            if (distance <= along) continue;

            along = distance;
            best = wing;
        }

        return best;
    }

    /// <summary>
    /// Aile d'un point qui n'est dans aucune salle comptée : celle de sa branche s'il est
    /// au-delà du capteur, aucune s'il est dans le Y, entre les trois capteurs.
    /// </summary>
    public static MiraWing WingOfCorridor(float x, float y, MiraSensors sensors)
    {
        var wing = Branch(x, y, sensors, out var along);
        return along > Distance(sensors.Fork, sensors.Of(wing)) ? wing : MiraWing.None;
    }

    /// <summary>Aile d'un joueur ou d'un cadavre : celle de sa salle, sinon celle de son couloir.</summary>
    /// <param name="room">Salle dont la zone contient le point, ou rien.</param>
    public static MiraWing WingOf(string? room, float x, float y, MiraSensors sensors)
    {
        var wing = WingOfRoom(room);
        return wing != MiraWing.None ? wing : WingOfCorridor(x, y, sensors);
    }

    /// <summary>
    /// Aile dont un point de la carte prend la couleur : celle de la salle dont le rectangle le
    /// contient, ou le borde de près ; sinon celle de son couloir. Les couleurs s'arrêtent donc
    /// aux capteurs, comme le compte : le couloir en Y, entre ses trois capteurs, n'a pas d'aile
    /// et reste gris (demande de l'utilisateur, 23 décembre 2026).
    /// </summary>
    public static MiraWing ColorWing(
        float x, float y, IReadOnlyList<(MiraWing Wing, float MinX, float MinY, float MaxX, float MaxY)> rooms, MiraSensors sensors)
    {
        var nearest = MiraWing.None;
        var gap = RoomMargin;
        for (var index = 0; index < rooms.Count; index++)
        {
            var room = rooms[index];
            var dx = Math.Max(0f, Math.Max(room.MinX - x, x - room.MaxX));
            var dy = Math.Max(0f, Math.Max(room.MinY - y, y - room.MaxY));
            if (dx <= 0f && dy <= 0f) return room.Wing;

            var distance = (float)Math.Sqrt((dx * dx) + (dy * dy));
            if (distance >= gap) continue;

            gap = distance;
            nearest = room.Wing;
        }

        return nearest != MiraWing.None ? nearest : WingOfCorridor(x, y, sensors);
    }

    /// <summary>
    /// Milieu d'une aile : centre du rectangle qui entoure ces points. Les points sont les coins
    /// des zones de ses salles, pour que le groupe tombe au milieu de ce qui est dessiné (les
    /// compteurs du jeu, eux, ne sont pas au centre de leur salle : le groupe de l'aile est en
    /// était décalé, vu le 23 décembre 2026).
    /// </summary>
    public static (float X, float Y) Middle(IReadOnlyList<(float X, float Y)> points)
    {
        if (points == null || points.Count == 0) return (0f, 0f);

        float minX = points[0].X, maxX = points[0].X, minY = points[0].Y, maxY = points[0].Y;
        for (var index = 1; index < points.Count; index++)
        {
            minX = Math.Min(minX, points[index].X);
            maxX = Math.Max(maxX, points[index].X);
            minY = Math.Min(minY, points[index].Y);
            maxY = Math.Max(maxY, points[index].Y);
        }

        return ((minX + maxX) / 2f, (minY + maxY) / 2f);
    }

    /// <summary>
    /// De combien descendre le point d'attache d'un groupe pour qu'il reste centré en hauteur :
    /// le jeu pose la première rangée de personnages sur ce point et empile les suivantes
    /// au-dessus. Une rangée : rien ; deux : une demi-rangée ; trois : une rangée.
    /// </summary>
    /// <param name="count">Personnages du groupe.</param>
    /// <param name="perRow">Personnages par rangée.</param>
    /// <param name="rowHeight">Écart entre deux rangées.</param>
    public static float GroupDrop(int count, int perRow, float rowHeight)
    {
        if (count <= 0 || perRow <= 0) return 0f;

        var rows = ((count - 1) / perRow) + 1;
        return (rows - 1) * rowHeight / 2f;
    }

    /// <summary>
    /// Couleur d'une aile, de 0 à 1 : celles du journal des portes (capture de l'utilisateur du
    /// 23 décembre 2026 : nord bleu, sud-ouest vert, sud-est orange). Le vert est celui que le
    /// jeu donne à toute la carte de la table.
    /// </summary>
    public static (float R, float G, float B) Color(MiraWing wing) => wing switch
    {
        MiraWing.North => (0.2f, 0.5f, 1f),
        MiraWing.West => (0f, 1f, 0f),
        MiraWing.East => (1f, 0.55f, 0f),

        // Couloir en Y : gris, aucune aile.
        _ => (0.65f, 0.65f, 0.65f),
    };

    /// <summary>Nom d'une aile, pour le journal.</summary>
    public static string Name(MiraWing wing) => wing switch
    {
        MiraWing.North => "nord",
        MiraWing.West => "ouest",
        MiraWing.East => "est",
        _ => "couloir en Y",
    };

    /// <summary>Résumé des totaux, pour le journal.</summary>
    public static string Describe(IReadOnlyDictionary<MiraWing, int> totals)
    {
        int Of(MiraWing wing) => totals.TryGetValue(wing, out var count) ? count : 0;

        return string.Format(
            CultureInfo.InvariantCulture,
            "nord {0}, ouest {1}, est {2} ; dans le couloir en Y, pas montrés : {3}",
            Of(MiraWing.North), Of(MiraWing.West), Of(MiraWing.East), Of(MiraWing.None));
    }

    private static float Along(float x, float y, MiraSensors sensors, MiraWing wing)
    {
        var sensor = sensors.Of(wing);
        var length = Distance(sensors.Fork, sensor);
        if (length <= 0f) return float.NegativeInfinity;

        return (((x - sensors.Fork.X) * (sensor.X - sensors.Fork.X)) + ((y - sensors.Fork.Y) * (sensor.Y - sensors.Fork.Y))) / length;
    }

    private static float Distance((float X, float Y) from, (float X, float Y) to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        return (float)Math.Sqrt((dx * dx) + (dy * dy));
    }
}
