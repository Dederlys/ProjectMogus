using System;
using System.Collections.Generic;
using ProjetMogus.Features.Maps.Layout;

namespace ProjetMogus.Tests;

/// <summary>
/// Table d'administration de MIRA HQ par ailes. Les positions sont celles du relevé de la carte
/// du 23 décembre 2026 (beta-tests, ProjetMogus-carte-MiraHQ.txt).
/// </summary>
public static class MiraAdminRulesTests
{
    // Capteurs du journal des portes, dans l'ordre où le jeu les range.
    private static readonly (float X, float Y)[] Loggers = { (17.84f, 15.75f), (22.36f, 7.12f), (13.30f, 7.12f) };

    // Rectangles des zones de salle (centre et taille du relevé).
    private static readonly (string Room, float X, float Y, float Width, float Height)[] Zones =
    {
        ("Launchpad", -5.73f, 4.12f, 11.80f, 8.41f),
        ("Cafeteria", 23.64f, 2.49f, 11.49f, 6.29f),
        ("Storage", 19.47f, 3.47f, 3.30f, 4.66f),
        ("Reactor", 2.45f, 13.21f, 4.89f, 7.20f),
        ("Laboratory", 9.78f, 12.49f, 4.97f, 5.75f),
        ("LockerRoom", 7.46f, 2.87f, 7.45f, 5.59f),
        ("Admin", 20.99f, 18.53f, 3.72f, 5.13f),
        ("Office", 14.55f, 18.78f, 3.66f, 4.53f),
        ("Greenhouse", 17.80f, 23.40f, 10.61f, 4.66f),
        ("Comms", 15.41f, 3.98f, 3.50f, 3.12f),
        ("Balcony", 23.61f, -2.56f, 11.53f, 2.46f),
        ("MedBay", 15.41f, -0.28f, 3.52f, 3.97f),
        ("Decontamination", 6.09f, 5.75f, 2.40f, 6.98f),
    };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Table de MIRA HQ : chaque salle comptée par le jeu est dans une aile, les treize", EveryRoomHasWing));
        tests.Add(("Table de MIRA HQ : Communications et Infirmerie sont à l'ouest", CommsAndMedBayAreWest));
        tests.Add(("Table de MIRA HQ : un couloir ou une salle inconnue n'a pas d'aile par son nom", HallwayHasNoWingByName));
        tests.Add(("Table de MIRA HQ : les capteurs sont reconnus par leur place, dans n'importe quel ordre", SensorsByPlace));
        tests.Add(("Table de MIRA HQ : pas de vue par ailes sans trois capteurs", NeedsThreeSensors));
        tests.Add(("Table de MIRA HQ : un joueur dans un couloir de l'aile est compté dans l'aile", CorridorsCount));
        tests.Add(("Table de MIRA HQ : un joueur dans le Y, entre les capteurs, n'est pas montré", YIsHidden));
        tests.Add(("Table de MIRA HQ : juste avant un capteur dans le Y, juste après dans l'aile", SensorIsTheLimit));
        tests.Add(("Table de MIRA HQ : dans une salle, le nom de la salle l'emporte sur la place", RoomWinsOverPlace));
        tests.Add(("Table de MIRA HQ : l'intérieur de chaque salle prend la couleur de son aile, son bord attend", RoomInsideIsCertain));
        tests.Add(("Table de MIRA HQ : le Y gris va du bas d'Office et d'Admin au coin d'entrée de chaque jambe", DrawnYLimits));
        tests.Add(("Table de MIRA HQ : loin du Y, rien n'est gris (bords de salle, couloir entre Réacteur et Laboratoire)", NoGreyAwayFromY));
        tests.Add(("Table de MIRA HQ : sur la tige du Y, le gris passe avant la zone d'Admin", YWinsOverRoomZone));
        tests.Add(("Table de MIRA HQ : un couloir prend la couleur de la salle où il mène, sans sauter le vide", SpreadFollowsDrawing));
        tests.Add(("Table de MIRA HQ : le gris du Y ne déborde pas sur les couloirs", YDoesNotSpread));
        tests.Add(("Table de MIRA HQ : un bout de dessin isolé prend la couleur la plus proche", IslandsTakeNearest));
        tests.Add(("Table de MIRA HQ : chaque groupe est à sa place, hors du Y", GroupPlaces));
        tests.Add(("Table de MIRA HQ : un groupe de plusieurs rangées reste centré en hauteur", GroupStaysCentered));
        tests.Add(("Table de MIRA HQ : trois couleurs distinctes, le vert du jeu à l'ouest", ThreeColors));
        tests.Add(("Table de MIRA HQ : résumé des totaux pour le journal", TotalsText));
    }

    private static MiraSensors Sensors()
    {
        Check.True(MiraAdminRules.TrySensors(Loggers, out var sensors), "Trois capteurs reconnus");
        return sensors;
    }

    private static List<(MiraWing Wing, float MinX, float MinY, float MaxX, float MaxY)> Rectangles()
    {
        var rectangles = new List<(MiraWing, float, float, float, float)>();
        foreach (var zone in Zones)
        {
            rectangles.Add((MiraAdminRules.WingOfRoom(zone.Room), zone.X - (zone.Width / 2f), zone.Y - (zone.Height / 2f), zone.X + (zone.Width / 2f), zone.Y + (zone.Height / 2f)));
        }

        return rectangles;
    }

    private static void EveryRoomHasWing()
    {
        var counts = new Dictionary<MiraWing, int>();
        foreach (var zone in Zones)
        {
            var wing = MiraAdminRules.WingOfRoom(zone.Room);
            Check.True(wing != MiraWing.None, $"Aile de la salle {zone.Room}");
            counts[wing] = counts.TryGetValue(wing, out var count) ? count + 1 : 1;
        }

        Check.Equal(3, counts[MiraWing.North], "Salles au nord");
        Check.Equal(7, counts[MiraWing.West], "Salles à l'ouest");
        Check.Equal(3, counts[MiraWing.East], "Salles à l'est");
    }

    private static void CommsAndMedBayAreWest()
    {
        Check.Equal(MiraWing.West, MiraAdminRules.WingOfRoom("Comms"), "Communications");
        Check.Equal(MiraWing.West, MiraAdminRules.WingOfRoom("MedBay"), "Infirmerie");
        Check.Equal(MiraWing.East, MiraAdminRules.WingOfRoom("Storage"), "Stockage, de l'autre côté");
    }

    private static void HallwayHasNoWingByName()
    {
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfRoom("Hallway"), "Couloir");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfRoom(null), "Aucune salle");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfRoom("Electrical"), "Salle d'une autre carte");
    }

    private static void SensorsByPlace()
    {
        var orders = new[]
        {
            new[] { Loggers[0], Loggers[1], Loggers[2] },
            new[] { Loggers[2], Loggers[0], Loggers[1] },
            new[] { Loggers[1], Loggers[2], Loggers[0] },
        };
        foreach (var order in orders)
        {
            Check.True(MiraAdminRules.TrySensors(order, out var sensors), "Trois capteurs");
            Check.Near(15.75f, sensors.North.Y, 0.001f, "Capteur du nord : le plus haut");
            Check.Near(13.30f, sensors.West.X, 0.001f, "Capteur de l'ouest : le plus à gauche des deux autres");
            Check.Near(22.36f, sensors.East.X, 0.001f, "Capteur de l'est");
        }

        var fork = Sensors().Fork;
        Check.Near(17.83f, fork.X, 0.01f, "Carrefour au milieu des deux pieds");
        Check.True(fork.Y > 7.12f && fork.Y < 15.75f, $"Carrefour entre les pieds et le capteur du nord : {fork.Y}");
    }

    private static void NeedsThreeSensors()
    {
        Check.True(!MiraAdminRules.TrySensors(new[] { Loggers[0], Loggers[1] }, out _), "Deux capteurs");
        Check.True(!MiraAdminRules.TrySensors(Array.Empty<(float, float)>(), out _), "Aucun capteur");
    }

    private static void CorridorsCount()
    {
        var sensors = Sensors();
        // Couloir qui descend entre les Vestiaires et les Communications (WoodHall).
        Check.Equal(MiraWing.West, MiraAdminRules.WingOf("Hallway", 12.39f, 1.68f, sensors), "Couloir des Vestiaires");
        // Couloir du bas, vers l'Aire de lancement (CarpetHall).
        Check.Equal(MiraWing.West, MiraAdminRules.WingOf("Hallway", 2.43f, -1.48f, sensors), "Couloir de l'Aire de lancement");
        // Hors de toute zone, entre la Décontamination et le Réacteur.
        Check.Equal(MiraWing.West, MiraAdminRules.WingOf(null, 5f, 9.4f, sensors), "Entre Décontamination et Réacteur");
        // Tige du Y au nord de son capteur, entre le Bureau et l'Administration.
        Check.Equal(MiraWing.North, MiraAdminRules.WingOf("Hallway", 17.84f, 17.5f, sensors), "Entre Bureau et Administration");
        // Pied de la jambe sud-est, au-dessus du Stockage et de la Cafétéria.
        Check.Equal(MiraWing.East, MiraAdminRules.WingOf("Hallway", 23.5f, 6.4f, sensors), "Au-dessus de la Cafétéria");
        // Passage entre la Cafétéria et le Balcon.
        Check.Equal(MiraWing.East, MiraAdminRules.WingOf(null, 20f, -0.9f, sensors), "Entre Cafétéria et Balcon");
    }

    private static void YIsHidden()
    {
        var sensors = Sensors();
        Check.Equal(MiraWing.None, MiraAdminRules.WingOf("Hallway", sensors.Fork.X, sensors.Fork.Y, sensors), "Carrefour");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOf("Hallway", 17.84f, 14f, sensors), "Tige, sous le capteur du nord");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOf("Hallway", 15.5f, 9.3f, sensors), "Jambe sud-ouest");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOf("Hallway", 20.2f, 9.3f, sensors), "Jambe sud-est");
    }

    private static void SensorIsTheLimit()
    {
        var sensors = Sensors();
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfCorridor(17.84f, 15.6f, sensors), "Juste sous le capteur du nord");
        Check.Equal(MiraWing.North, MiraAdminRules.WingOfCorridor(17.84f, 15.9f, sensors), "Juste au-dessus du capteur du nord");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfCorridor(13.5f, 7.32f, sensors), "Juste avant le capteur du sud-ouest");
        Check.Equal(MiraWing.West, MiraAdminRules.WingOfCorridor(13.1f, 6.92f, sensors), "Juste après le capteur du sud-ouest");
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfCorridor(22.16f, 7.32f, sensors), "Juste avant le capteur du sud-est");
        Check.Equal(MiraWing.East, MiraAdminRules.WingOfCorridor(22.56f, 6.92f, sensors), "Juste après le capteur du sud-est");
    }

    private static void RoomWinsOverPlace()
    {
        var sensors = Sensors();
        // Le Laboratoire est à la hauteur du Y : par sa seule place, il tomberait dans le couloir.
        Check.Equal(MiraWing.None, MiraAdminRules.WingOfCorridor(9.78f, 12.49f, sensors), "Place du Laboratoire, sans son nom");
        Check.Equal(MiraWing.West, MiraAdminRules.WingOf("Laboratory", 9.78f, 12.49f, sensors), "Laboratoire");
        Check.Equal(MiraWing.West, MiraAdminRules.WingOf("Reactor", 2.45f, 13.21f, sensors), "Réacteur");
    }

    private static void RoomInsideIsCertain()
    {
        var rectangles = Rectangles();
        foreach (var zone in Zones)
        {
            var wing = MiraAdminRules.WingOfRoom(zone.Room);
            Check.Equal(Array.IndexOf(MiraAdminRules.ColorParts, wing), MiraAdminRules.Seed(zone.X, zone.Y, rectangles), $"Centre de {zone.Room}");
        }

        // Bord droit des Communications : sa zone s'arrête à 17,16, celle du Stockage commence à 17,82
        // et le dessin est décalé ; ni l'un ni l'autre n'est certain, la coloration de proche en proche décide.
        Check.Equal(MiraAdminRules.Unlabelled, MiraAdminRules.Seed(17.0f, 4f, rectangles), "Bord droit des Communications");
        Check.Equal(MiraAdminRules.Unlabelled, MiraAdminRules.Seed(17.5f, 4f, rectangles), "Entre Communications et Stockage");
        Check.Equal(MiraAdminRules.Unlabelled, MiraAdminRules.Seed(18.0f, 4f, rectangles), "Bord gauche du Stockage");
        Check.Equal(MiraAdminRules.Unlabelled, MiraAdminRules.Seed(12.39f, 1.68f, rectangles), "Couloir des Vestiaires");
    }

    private static void DrawnYLimits()
    {
        var fork = MiraAdminRules.DrawnFork;
        Check.True(MiraAdminRules.InDrawnY(fork.X, fork.Y), "Carrefour");
        Check.True(MiraAdminRules.InDrawnY(18.26f, 14f), "Tige");
        Check.True(MiraAdminRules.InDrawnY(16f, 9.7f), "Jambe sud-ouest");
        Check.True(MiraAdminRules.InDrawnY(20.5f, 9.7f), "Jambe sud-est");
        Check.True(MiraAdminRules.InDrawnY(18.26f, 10.5f), "Entre les deux jambes, sous le carrefour");

        // Nord : le bas d'Office et d'Admin, 0,9 plus haut que le capteur (15,75).
        Check.True(MiraAdminRules.InDrawnY(18.26f, 16.6f), "Juste sous le bas d'Office et d'Admin");
        Check.True(!MiraAdminRules.InDrawnY(18.26f, 16.7f), "Juste au-dessus : couloir de l'aile nord");
        Check.True(MiraAdminRules.InDrawnY(18.26f, 15.9f), "Au-dessus du capteur du nord, encore gris sur le dessin");

        // Sud-ouest et sud-est : le coin d'entrée de la jambe, à la même distance du carrefour.
        Check.True(MiraAdminRules.InDrawnY(14.0f, 7.68f), "Juste avant le coin du sud-ouest");
        Check.True(!MiraAdminRules.InDrawnY(13.6f, 7.28f), "Juste après le coin du sud-ouest");
        Check.True(MiraAdminRules.InDrawnY(22.52f, 7.68f), "Juste avant le coin du sud-est");
        Check.True(!MiraAdminRules.InDrawnY(22.92f, 7.28f), "Juste après le coin du sud-est");

        var west = MiraAdminRules.DrawnWestEnd;
        var east = MiraAdminRules.DrawnEastEnd;
        Check.Near(fork.X - west.X, east.X - fork.X, 0.02f, "Les deux jambes ont la même longueur, en x");
        Check.Near(west.Y, east.Y, 0.001f, "Les deux jambes s'arrêtent à la même hauteur");
        Check.Near(fork.X - west.X, fork.Y - west.Y, 0.02f, "Jambes à 45 degrés");

        // La limite du sud-est est celle que l'utilisateur a validée : elle passe par le capteur.
        var sensors = Sensors();
        Check.Near(sensors.East.X - sensors.East.Y, east.X - east.Y, 0.05f, "Limite du sud-est sur son capteur");
    }

    private static void NoGreyAwayFromY()
    {
        // Les défauts vus sur la capture du 23 décembre 2026 : du gris loin du Y.
        Check.True(!MiraAdminRules.InDrawnY(17.6f, 4f), "Bord droit des Communications");
        Check.True(!MiraAdminRules.InDrawnY(17.6f, 0.5f), "Bord droit de l'Infirmerie");
        Check.True(!MiraAdminRules.InDrawnY(19.5f, 5.9f), "Haut du Stockage");
        Check.True(!MiraAdminRules.InDrawnY(12.5f, 13f), "Bord droit du Laboratoire");
        Check.True(!MiraAdminRules.InDrawnY(6f, 14f), "Couloir entre Réacteur et Laboratoire");
        Check.True(!MiraAdminRules.InDrawnY(14.2f, 5.9f), "Coin haut gauche des Communications");
        Check.True(!MiraAdminRules.InDrawnY(16.0f, 16.6f), "Bas d'Office, à gauche de la tige");
        Check.True(!MiraAdminRules.InDrawnY(20.5f, 16.6f), "Bas d'Admin, à droite de la tige");
        Check.True(!MiraAdminRules.InDrawnY(18.26f, 19f), "Couloir entre Office et Admin");
    }

    private static void YWinsOverRoomZone()
    {
        // La zone d'Admin commence à x = 19,13 et y = 15,97 : elle recouvre le bord droit de la tige.
        Check.Equal(MiraAdminRules.YPart, MiraAdminRules.Seed(19.4f, 16.2f, Rectangles()), "Tige du Y sous Admin");
        Check.Equal(MiraAdminRules.YPart, Array.IndexOf(MiraAdminRules.ColorParts, MiraWing.None), "Rang du Y parmi les morceaux");
    }

    // Petite image d'essai : une ligne par chaîne, de haut en bas. « . » transparent, « - » dessiné
    // sans morceau, « N », « O », « E » intérieur d'une salle du nord, de l'ouest, de l'est, « Y » le Y.
    private static (int Width, int Height, int[] Labels, bool[] Drawn) Picture(params string[] lines)
    {
        var width = lines[0].Length;
        var labels = new int[width * lines.Length];
        var drawn = new bool[labels.Length];
        for (var line = 0; line < lines.Length; line++)
        {
            Check.Equal(width, lines[line].Length, $"Largeur de la ligne {line}");
            for (var column = 0; column < width; column++)
            {
                var sign = lines[line][column];
                var index = (line * width) + column;
                drawn[index] = sign != '.';
                labels[index] = sign switch { 'N' => 0, 'O' => 1, 'E' => 2, 'Y' => MiraAdminRules.YPart, _ => MiraAdminRules.Unlabelled };
            }
        }

        return (width, lines.Length, labels, drawn);
    }

    private static string Painted(int width, int[] labels, bool[] drawn)
    {
        var text = new System.Text.StringBuilder();
        for (var index = 0; index < labels.Length; index++)
        {
            if (index > 0 && index % width == 0) text.Append('/');
            text.Append(!drawn[index] ? '.' : labels[index] switch { 0 => 'N', 1 => 'O', 2 => 'E', MiraAdminRules.YPart => 'Y', _ => '?' });
        }

        return text.ToString();
    }

    private static void SpreadFollowsDrawing()
    {
        // Le contour droit de la salle de l'ouest touche presque la salle de l'est, mais un vide les sépare :
        // il reste à l'ouest. Le couloir du bas relie les deux salles : chacune en colore la moitié.
        var (width, height, labels, drawn) = Picture(
            "OO--.-EE",
            "OO--.-EE",
            "--------");
        var (byDrawing, _) = MiraAdminRules.Spread(width, height, labels, drawn);
        Check.Equal("OOOO.EEE/OOOO.EEE/OOOOEEEE", Painted(width, labels, drawn), "Image colorée");
        Check.Equal(14, byDrawing, "Points colorés en suivant le dessin");
    }

    private static void YDoesNotSpread()
    {
        // Un couloir entre le Y et une salle : il prend la couleur de la salle, même plus loin que le Y.
        var (width, height, labels, drawn) = Picture("N----YYY----E");
        MiraAdminRules.Spread(width, height, labels, drawn);
        Check.Equal("NNNNNYYYEEEEE", Painted(width, labels, drawn), "Le Y garde ses limites");
    }

    private static void IslandsTakeNearest()
    {
        // Un bout de dessin que rien ne relie à une salle : il prend le morceau le plus proche.
        var (width, height, labels, drawn) = Picture("OO.-...E", "OO.....E");
        var (byDrawing, byDistance) = MiraAdminRules.Spread(width, height, labels, drawn);
        Check.Equal("OO.O...E/OO.....E", Painted(width, labels, drawn), "Bout isolé");
        Check.Equal(0, byDrawing, "Rien à colorer en suivant le dessin");
        Check.Equal(10, byDistance, "Tout le reste est réparti, points transparents compris");
        Check.True(Array.TrueForAll(labels, label => label != MiraAdminRules.Unlabelled), "Aucun point sans morceau");
    }

    private static void GroupPlaces()
    {
        var sensors = Sensors();
        foreach (var wing in MiraAdminRules.Wings)
        {
            var place = MiraAdminRules.GroupPlace(wing);
            Check.True(!MiraAdminRules.InDrawnY(place.X, place.Y), $"Groupe {wing} hors du Y dessiné");
            Check.Equal(wing, MiraAdminRules.WingOfCorridor(place.X, place.Y, sensors), $"Groupe {wing} du bon côté de son capteur");
        }

        // Nord : dans le couloir entre Office et Admin, sur l'axe du Y dessiné.
        var north = MiraAdminRules.GroupPlace(MiraWing.North);
        Check.Near(MiraAdminRules.DrawnFork.X, north.X, 0.001f, "Groupe du nord sur l'axe du Y");
        Check.True(north.Y > MiraAdminRules.DrawnNorthEnd.Y + 1f, "Groupe du nord au-dessus de la limite du Y");

        // Est : remonté et recentré (il était en (24,0 ; -0,6) sur la capture, « un peu bas »).
        var east = MiraAdminRules.GroupPlace(MiraWing.East);
        Check.True(east.Y > 0.5f && east.Y < 2f, $"Groupe de l'est au milieu de la partie orange : {east.Y}");
    }

    private static void GroupStaysCentered()
    {
        Check.Near(0f, MiraAdminRules.GroupDrop(1, 5, 0.3f), 0.0001f, "Un personnage");
        Check.Near(0f, MiraAdminRules.GroupDrop(5, 5, 0.3f), 0.0001f, "Une rangée pleine");
        Check.Near(0.15f, MiraAdminRules.GroupDrop(6, 5, 0.3f), 0.0001f, "Deux rangées : une demi-rangée plus bas");
        Check.Near(0.15f, MiraAdminRules.GroupDrop(9, 5, 0.3f), 0.0001f, "Neuf personnages, deux rangées");
        Check.Near(0.3f, MiraAdminRules.GroupDrop(11, 5, 0.3f), 0.0001f, "Trois rangées : une rangée plus bas");
        Check.Near(0f, MiraAdminRules.GroupDrop(0, 5, 0.3f), 0.0001f, "Personne");
        Check.Near(0f, MiraAdminRules.GroupDrop(4, 0, 0.3f), 0.0001f, "Rangées sans largeur");
    }

    private static void ThreeColors()
    {
        var north = MiraAdminRules.Color(MiraWing.North);
        var west = MiraAdminRules.Color(MiraWing.West);
        var east = MiraAdminRules.Color(MiraWing.East);
        Check.True(north.B > north.R && north.B > north.G, "Nord : bleu");
        Check.True(west.G > west.R && west.G > west.B, "Ouest : vert");
        Check.True(east.R > east.G && east.G > east.B, "Est : orange");
        Check.Near(1f, west.G, 0.001f, "Ouest : le vert du jeu");
        Check.Near(0f, west.R + west.B, 0.001f, "Ouest : vert pur");
    }

    private static void TotalsText()
    {
        var totals = new Dictionary<MiraWing, int> { [MiraWing.North] = 2, [MiraWing.West] = 4, [MiraWing.None] = 1 };
        Check.Equal("nord 2, ouest 4, est 0 ; dans le couloir en Y, pas montrés : 1", MiraAdminRules.Describe(totals), "Résumé");
    }
}
