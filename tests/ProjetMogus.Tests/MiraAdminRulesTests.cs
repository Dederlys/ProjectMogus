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
        tests.Add(("Table de MIRA HQ : chaque salle prend la couleur de son aile, coins compris", RoomsTakeWingColor));
        tests.Add(("Table de MIRA HQ : le Y reste gris entre ses capteurs, la couleur de l'aile commence au capteur", YStaysGrey));
        tests.Add(("Table de MIRA HQ : le bord d'une salle, juste hors de sa zone, garde la couleur de la salle", RoomEdgeKeepsColor));
        tests.Add(("Table de MIRA HQ : milieu d'une aile au centre de ce que couvrent ses salles", MiddleOfWing));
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

    private static void RoomsTakeWingColor()
    {
        var sensors = Sensors();
        var rectangles = Rectangles();
        foreach (var zone in Zones)
        {
            var wing = MiraAdminRules.WingOfRoom(zone.Room);
            var halfWidth = (zone.Width / 2f) - 0.05f;
            var halfHeight = (zone.Height / 2f) - 0.05f;
            foreach (var (dx, dy) in new[] { (0f, 0f), (-1f, -1f), (-1f, 1f), (1f, -1f), (1f, 1f) })
            {
                var x = zone.X + (dx * halfWidth);
                var y = zone.Y + (dy * halfHeight);
                Check.Equal(wing, MiraAdminRules.ColorWing(x, y, rectangles, sensors), $"Couleur de {zone.Room} en ({x} ; {y})");
            }
        }
    }

    private static void YStaysGrey()
    {
        var sensors = Sensors();
        var rectangles = Rectangles();
        Check.Equal(MiraWing.None, MiraAdminRules.ColorWing(sensors.Fork.X, sensors.Fork.Y, rectangles, sensors), "Carrefour");
        Check.Equal(MiraWing.None, MiraAdminRules.ColorWing(17.84f, 14f, rectangles, sensors), "Tige du Y, sous le capteur du nord");
        Check.Equal(MiraWing.None, MiraAdminRules.ColorWing(15.5f, 9.3f, rectangles, sensors), "Jambe sud-ouest");
        Check.Equal(MiraWing.None, MiraAdminRules.ColorWing(20.2f, 9.3f, rectangles, sensors), "Jambe sud-est");

        Check.Equal(MiraWing.North, MiraAdminRules.ColorWing(17.84f, 15.9f, rectangles, sensors), "Juste au-dessus du capteur du nord");
        Check.Equal(MiraWing.West, MiraAdminRules.ColorWing(13.1f, 6.92f, rectangles, sensors), "Juste après le capteur du sud-ouest");
        Check.Equal(MiraWing.East, MiraAdminRules.ColorWing(22.56f, 6.92f, rectangles, sensors), "Juste après le capteur du sud-est");
        Check.Equal(MiraWing.West, MiraAdminRules.ColorWing(12.39f, 1.68f, rectangles, sensors), "Couloir des Vestiaires");

        // La couleur et le compte s'arrêtent au même endroit.
        foreach (var (x, y) in new[] { (17.84f, 14f), (17.84f, 17.5f), (15.5f, 9.3f), (12.39f, 1.68f), (23.5f, 6.4f), (20.2f, 9.3f) })
        {
            Check.Equal(MiraAdminRules.WingOfCorridor(x, y, sensors), MiraAdminRules.ColorWing(x, y, rectangles, sensors), $"Couloir en ({x} ; {y}) : même aile pour la couleur et pour le compte");
        }

        var grey = MiraAdminRules.Color(MiraWing.None);
        Check.True(Math.Abs(grey.R - grey.G) < 0.001f && Math.Abs(grey.G - grey.B) < 0.001f, "Le Y est gris");
        Check.Equal(4, MiraAdminRules.ColorParts.Length, "Quatre morceaux : trois ailes et le Y");
    }

    private static void RoomEdgeKeepsColor()
    {
        var sensors = Sensors();
        var rectangles = Rectangles();
        // Bord droit du Laboratoire, à la hauteur du Y : sans la marge, il prenait la couleur du couloir
        // (liseré bleu vu sur la capture du 23 décembre 2026).
        Check.Equal(MiraWing.West, MiraAdminRules.ColorWing(12.45f, 14.8f, rectangles, sensors), "Bord droit du Laboratoire");
        Check.Equal(MiraWing.North, MiraAdminRules.ColorWing(12.55f, 18f, rectangles, sensors), "Bord gauche du Bureau");
        // Au-delà de la marge, la règle des couloirs reprend.
        Check.Equal(MiraWing.None, MiraAdminRules.ColorWing(12.27f + MiraAdminRules.RoomMargin + 0.3f, 12.5f, rectangles, sensors), "Plus loin que la marge, à droite du Laboratoire");
    }

    private static (float X, float Y) MiddleOf(MiraWing wing)
    {
        var corners = new List<(float X, float Y)>();
        foreach (var room in Rectangles())
        {
            if (room.Wing != wing) continue;

            corners.Add((room.MinX, room.MinY));
            corners.Add((room.MaxX, room.MaxY));
        }

        return MiraAdminRules.Middle(corners);
    }

    private static void MiddleOfWing()
    {
        // Aile est : du bord gauche du Stockage au bord droit de la Cafétéria, du bas du Balcon au haut du Stockage.
        var east = MiddleOf(MiraWing.East);
        Check.Near(23.60f, east.X, 0.02f, "Milieu de l'est, en x");
        Check.Near(1.005f, east.Y, 0.02f, "Milieu de l'est, en y");

        // Aile nord : entre le Bureau et l'Administration, à la hauteur du bas de la Serre.
        var north = MiddleOf(MiraWing.North);
        Check.True(north.X > 16.38f && north.X < 19.13f, $"Milieu du nord entre le Bureau et l'Administration : {north.X}");
        Check.Near(20.85f, north.Y, 0.05f, "Milieu du nord, en y");

        // Aile ouest : de l'Aire de lancement à l'Infirmerie, du bas de l'Infirmerie au haut du Réacteur.
        var west = MiddleOf(MiraWing.West);
        Check.Near(2.77f, west.X, 0.05f, "Milieu de l'ouest, en x");
        Check.Near(7.27f, west.Y, 0.05f, "Milieu de l'ouest, en y");

        var alone = MiraAdminRules.Middle(new[] { (1.5f, -2f) });
        Check.Near(1.5f, alone.X, 0.001f, "Un seul compteur, en x");
        Check.Near(-2f, alone.Y, 0.001f, "Un seul compteur, en y");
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
