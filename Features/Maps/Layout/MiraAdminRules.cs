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
/// montré et reste gris. Le compte suit les capteurs du jeu ; la couleur suit le dessin de la
/// carte, qui est un schéma et ne tombe pas exactement sur les capteurs.
/// Règles pures, couvertes par les tests ; l'affichage est dans MiraAdminView.
/// </summary>
public static class MiraAdminRules
{
    public static readonly MiraWing[] Wings = { MiraWing.North, MiraWing.West, MiraWing.East };

    /// <summary>Morceaux de la carte recolorée : les trois ailes, puis le couloir en Y, laissé gris.</summary>
    public static readonly MiraWing[] ColorParts = { MiraWing.North, MiraWing.West, MiraWing.East, MiraWing.None };

    /// <summary>Rang, dans <see cref="ColorParts"/>, du couloir en Y.</summary>
    public const int YPart = 3;

    /// <summary>Point de l'image dont le morceau n'est pas encore connu.</summary>
    public const int Unlabelled = -1;

    // Le couloir en Y tel qu'il est DESSINÉ sur la carte du jeu, en coordonnées du monde (celles
    // qu'un joueur aurait pour apparaître à cet endroit de la carte). Mesuré sur la capture de
    // l'utilisateur du 23 décembre 2026, au pixel près : le dessin est un schéma, décalé d'environ
    // 0,5 vers la droite par rapport aux salles du jeu, et ses coins ne tombent pas sur les capteurs.
    // Limites choisies par l'utilisateur : au nord, le bas d'Office et d'Admin ; au sud-ouest et au
    // sud-est, le coin où la jambe du Y rejoint le couloir de l'aile (les deux à la même distance
    // du carrefour ; celle du sud-est tombe sur son capteur).

    /// <summary>Carrefour du Y dessiné.</summary>
    public static readonly (float X, float Y) DrawnFork = (18.26f, 11.94f);

    /// <summary>Bout nord du Y dessiné : le bas d'Office et d'Admin.</summary>
    public static readonly (float X, float Y) DrawnNorthEnd = (18.26f, 16.65f);

    /// <summary>Bout sud-ouest du Y dessiné : le coin d'entrée de la jambe.</summary>
    public static readonly (float X, float Y) DrawnWestEnd = (13.80f, 7.48f);

    /// <summary>Bout sud-est du Y dessiné : le coin d'entrée de la jambe.</summary>
    public static readonly (float X, float Y) DrawnEastEnd = (22.72f, 7.48f);

    /// <summary>
    /// Demi-largeur des trois bandes du Y. Plus large que le couloir dessiné (1,3 avec son
    /// contour), pour que le contour soit gris lui aussi ; rien d'autre n'est dessiné à cette
    /// distance entre le carrefour et les trois bouts.
    /// </summary>
    public const float DrawnHalfWidth = 1.6f;

    /// <summary>
    /// Retrait, dans le monde, du rectangle d'une salle avant d'en colorer l'intérieur : le dessin
    /// d'une salle ne tombe pas exactement sur sa zone de jeu, et le bord d'une zone peut recouvrir
    /// le contour de la salle voisine (Communications et Stockage sont à 0,8 l'un de l'autre).
    /// </summary>
    public const float SeedInset = 0.6f;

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

    /// <summary>Vrai si ce point de la carte est dans le couloir en Y dessiné, entre ses trois bouts.</summary>
    public static bool InDrawnY(float x, float y) =>
        InBand(x, y, DrawnFork, DrawnNorthEnd) || InBand(x, y, DrawnFork, DrawnWestEnd) || InBand(x, y, DrawnFork, DrawnEastEnd);

    /// <summary>Bande droite du carrefour à un bout, coupée net aux deux extrémités.</summary>
    private static bool InBand(float x, float y, (float X, float Y) from, (float X, float Y) to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var length = (float)Math.Sqrt((dx * dx) + (dy * dy));
        if (length <= 0f) return false;

        var along = (((x - from.X) * dx) + ((y - from.Y) * dy)) / length;
        var aside = Math.Abs((((x - from.X) * dy) - ((y - from.Y) * dx)) / length);
        return along >= 0f && along <= length && aside <= DrawnHalfWidth;
    }

    /// <summary>
    /// Morceau certain d'un point de la carte, avant la coloration de proche en proche : le Y s'il
    /// est dans le couloir en Y dessiné ; l'aile d'une salle s'il est bien à l'intérieur de sa zone
    /// (à plus de <see cref="SeedInset"/> de son bord) ; sinon inconnu. Le Y passe avant les salles :
    /// la zone d'Admin descend un peu sous le bas du dessin d'Admin, sur la tige du Y.
    /// </summary>
    public static int Seed(float x, float y, IReadOnlyList<(MiraWing Wing, float MinX, float MinY, float MaxX, float MaxY)> rooms)
    {
        if (InDrawnY(x, y)) return YPart;

        for (var index = 0; index < rooms.Count; index++)
        {
            var room = rooms[index];
            if (x < room.MinX + SeedInset || x > room.MaxX - SeedInset || y < room.MinY + SeedInset || y > room.MaxY - SeedInset) continue;

            return Array.IndexOf(ColorParts, room.Wing);
        }

        return Unlabelled;
    }

    /// <summary>
    /// Colore de proche en proche ce qui n'a pas encore de morceau. Chaque point dessiné prend la
    /// couleur de l'aile la plus proche en ne passant que par des points dessinés : un couloir prend
    /// la couleur de la salle où il mène, le contour d'une salle celle de sa salle, et rien ne
    /// saute le vide entre deux ailes voisines. Le Y ne s'étend pas : il s'arrête à ses limites.
    /// Les points restés seuls (dessin isolé, points transparents) prennent ensuite le morceau le
    /// plus proche, à vol d'oiseau, pour que l'image entière soit répartie.
    /// </summary>
    /// <param name="width">Largeur de l'image, en points.</param>
    /// <param name="height">Hauteur de l'image, en points.</param>
    /// <param name="labels">Morceau de chaque point, ou <see cref="Unlabelled"/> ; complété sur place.</param>
    /// <param name="drawn">Vrai pour un point dessiné (non transparent).</param>
    /// <returns>Points colorés en passant par le dessin, puis points colorés à vol d'oiseau.</returns>
    public static (int ByDrawing, int ByDistance) Spread(int width, int height, int[] labels, bool[] drawn)
    {
        var queue = new int[labels.Length];
        var head = 0;
        var tail = 0;
        for (var index = 0; index < labels.Length; index++)
        {
            if (labels[index] != Unlabelled && labels[index] != YPart) queue[tail++] = index;
        }

        var byDrawing = Flood(width, height, labels, drawn, queue, ref head, ref tail);

        // Deuxième passe : tout ce qui a un morceau, Y compris, s'étend à ce qui reste.
        head = 0;
        tail = 0;
        for (var index = 0; index < labels.Length; index++)
        {
            if (labels[index] != Unlabelled) queue[tail++] = index;
        }

        var byDistance = Flood(width, height, labels, null, queue, ref head, ref tail);
        return (byDrawing, byDistance);
    }

    private static int Flood(int width, int height, int[] labels, bool[]? only, int[] queue, ref int head, ref int tail)
    {
        var filled = 0;
        while (head < tail)
        {
            var index = queue[head++];
            var label = labels[index];
            var column = index % width;
            var line = index / width;
            for (var side = 0; side < 4; side++)
            {
                var c = column + (side == 0 ? -1 : side == 1 ? 1 : 0);
                var l = line + (side == 2 ? -1 : side == 3 ? 1 : 0);
                if (c < 0 || c >= width || l < 0 || l >= height) continue;

                var next = (l * width) + c;
                if (labels[next] != Unlabelled || (only != null && !only[next])) continue;

                labels[next] = label;
                queue[tail++] = next;
                filled++;
            }
        }

        return filled;
    }

    /// <summary>
    /// Place du groupe d'une aile sur la carte, en coordonnées du monde. Mesurées sur les captures
    /// de l'utilisateur du 23 décembre 2026 : au nord, dans le couloir entre Office et Admin ; à
    /// l'ouest, au centre de ce que couvrent les salles de l'aile (les deux validées telles
    /// quelles) ; à l'est, au centre de la partie orange du dessin.
    /// </summary>
    public static (float X, float Y) GroupPlace(MiraWing wing) => wing switch
    {
        MiraWing.North => (18.26f, 19.18f),
        MiraWing.West => (2.77f, 7.27f),
        MiraWing.East => (24.17f, 1.23f),
        _ => DrawnFork,
    };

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
