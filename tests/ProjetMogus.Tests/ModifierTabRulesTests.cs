using System;
using System.Collections.Generic;
using ProjetMogus.Features.ModifierMenu;

namespace ProjetMogus.Tests;

/// <summary>Onglet Modificateurs : une ligne par modificateur, comme l'onglet Rôles.</summary>
public static class ModifierTabRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Onglet Modificateurs : nombre et chance sur la ligne, le reste derrière la roue", Gear));
        tests.Add(("Onglet Modificateurs : − et + suivent le pas et reprennent à l'autre borne", Next));
        tests.Add(("Onglet Modificateurs : demi-pas de la chance avec Maj", HalfStep));
        tests.Add(("Onglet Modificateurs : nombre et chance affichés", Display));
        tests.Add(("Onglet Modificateurs : lignes par ordre alphabétique", Order));
        tests.Add(("Onglet Modificateurs : place des lignes et bornes du défilement", Layout));
        tests.Add(("Onglet Modificateurs : repère de l'onglet Rôles, valeur habituelle si la mesure est absurde", Offset));
        tests.Add(("Menu des réglages : Rôles et Modificateurs côte à côte quand quatre rangées déborderaient", SharesRow));
    }

    private static void SharesRow()
    {
        Check.True(ModifierTabRules.SharesRow(settingsShown: true, rolesShown: true, modifiersShown: true, alreadySmall: false), "Quatre rangées avec Presets : on partage");
        Check.True(!ModifierTabRules.SharesRow(settingsShown: false, rolesShown: true, modifiersShown: true, alreadySmall: false), "Sans Réglages, trois rangées : les grands boutons tiennent");
        Check.True(!ModifierTabRules.SharesRow(settingsShown: true, rolesShown: true, modifiersShown: false, alreadySmall: false), "Sans Modificateurs : rien à partager");
        Check.True(!ModifierTabRules.SharesRow(settingsShown: true, rolesShown: false, modifiersShown: true, alreadySmall: false), "Sans Rôles : rien à partager");
        Check.True(!ModifierTabRules.SharesRow(true, true, true, alreadySmall: true), "MiraAPI a déjà mis ses petits boutons : on n'y touche pas");
    }

    private static void Gear()
    {
        Check.True(ModifierTabRules.IsOnRow("Chance"), "La chance est sur la ligne");
        Check.True(ModifierTabRules.IsOnRow("Amount"), "Le nombre est sur la ligne");
        Check.True(!ModifierTabRules.IsOnRow("ImpostorChance"), "La chance d'un amoureux imposteur est derrière la roue");
        Check.True(!ModifierTabRules.IsOnRow(null), "Une option sans nom reste accessible par la roue");

        Check.True(!ModifierTabRules.HasGear(new[] { "Chance" }), "Chance seule : pas de roue");
        Check.True(!ModifierTabRules.HasGear(new[] { "Chance", "Amount" }), "Départage : pas de roue");
        Check.True(ModifierTabRules.HasGear(new[] { "Chance", "Amount", "TrailDuration" }), "Sanglant : une roue");
        Check.True(ModifierTabRules.HasGear(new[] { "Chance", "Amount", "ImpostorChance", "BothDie", "Chat" }), "Amoureux : une roue");
    }

    private static void Next()
    {
        Check.Equal(10f, ModifierTabRules.Next(0, 0, 100, 10, up: true), "Chance 0, +");
        Check.Equal(90f, ModifierTabRules.Next(100, 0, 100, 10, up: false), "Chance 100, −");
        Check.Equal(100f, ModifierTabRules.Next(90, 0, 100, 10, up: true), "Chance 90, + : la borne est atteinte");
        Check.Equal(0f, ModifierTabRules.Next(100, 0, 100, 10, up: true), "Chance 100, + : reprend à 0");
        Check.Equal(100f, ModifierTabRules.Next(0, 0, 100, 10, up: false), "Chance 0, − : reprend à 100");
        Check.Equal(0f, ModifierTabRules.Next(95, 0, 100, 10, up: true), "Chance 95, + : dépasse, reprend à 0");

        Check.Equal(15f, ModifierTabRules.Next(1, 1, 15, 1, up: false), "Caméléons 1, − : minimum 1, reprend à 15");
        Check.Equal(1f, ModifierTabRules.Next(15, 1, 15, 1, up: true), "Caméléons 15, + : reprend à 1");
        Check.Equal(0f, ModifierTabRules.Next(1, 0, 15, 1, up: false), "Appâts 1, − : minimum 0");
        Check.Equal(15f, ModifierTabRules.Next(0, 0, 15, 1, up: false), "Appâts 0, − : reprend à 15");

        Check.Equal(0f, ModifierTabRules.Next(1, 0, 1, 1, up: false), "Couple 1, − : aucun");
        Check.Equal(1f, ModifierTabRules.Next(0, 0, 1, 1, up: true), "Couple 0, + : un");
        Check.Equal(0f, ModifierTabRules.Next(1, 0, 1, 1, up: true), "Couple 1, + : jamais 2, reprend à 0");
    }

    private static void HalfStep()
    {
        Check.Equal(10f, ModifierTabRules.ChanceStep(10, shift: false), "Sans Maj");
        Check.Equal(5f, ModifierTabRules.ChanceStep(10, shift: true), "Avec Maj");
    }

    private static void Display()
    {
        Check.Equal("3", ModifierTabRules.CountText(3), "Nombre réglé");
        Check.Equal("0", ModifierTabRules.CountText(0), "Nombre 0");
        Check.Equal("1", ModifierTabRules.CountText(null), "Sans réglage de nombre : 1");
        Check.Equal("50%", ModifierTabRules.ChanceText(50), "Chance");
        Check.Equal("0%", ModifierTabRules.ChanceText(0), "Chance nulle");
        Check.Equal("", ModifierTabRules.ChanceText(null), "Groupe sans chance");
    }

    private static void Order()
    {
        var names = ModifierTabRules.Order(new[] { "Sanglant", "Départage", "Appât", "amoureux", "Caméléon" }, name => name);
        Check.Equal("amoureux, Appât, Caméléon, Départage, Sanglant", string.Join(", ", names), "Ordre");
    }

    private static void Layout()
    {
        Check.Near(1.678, ModifierTabRules.ListRowY(0), 0.001, "Première ligne, sous l'en-tête");
        Check.Near(0.43, ModifierTabRules.ListRowY(0) - ModifierTabRules.ListRowY(1), 0.001, "Écart entre deux lignes");
        Check.Near(0.94, ModifierTabRules.PageRowY(0), 0.001, "Premier réglage d'une page, sous le retour et le nom");

        // MiraAPI calcule la borne basse ainsi ; elle doit rester sous la borne haute (min).
        static float Max(float end) => -end - ModifierTabRules.ScrollMargin;
        Check.Near(0.01, Max(ModifierTabRules.ScrollEnd(ModifierTabRules.ListRowY(5), 0)), 0.001, "5 lignes : tout tient, pas de défilement");
        Check.Near(0.51, Max(ModifierTabRules.ScrollEnd(ModifierTabRules.ListRowY(5), 0.5f)), 0.001, "Même chose avec une borne haute différente");

        var end = ModifierTabRules.ListRowY(20);
        Check.Near(Max(end), Max(ModifierTabRules.ScrollEnd(end, 0)), 0.001, "20 lignes : défilement jusqu'à la dernière");
        Check.True(Max(end) > 1, "20 lignes : il y a bien de quoi défiler");
    }

    private static void Offset()
    {
        Check.Equal(-0.4f, ModifierTabRules.Offset(-0.4f), "Mesure plausible : gardée");
        Check.Near(-0.463, ModifierTabRules.Offset(float.NaN), 0.001, "Mesure impossible");
        Check.Near(-0.463, ModifierTabRules.Offset(40), 0.001, "Mesure hors de l'écran");
        Check.Equal(1.1f, ModifierTabRules.Scale(1.1f), "Échelle plausible : gardée");
        Check.Equal(1f, ModifierTabRules.Scale(0), "Échelle nulle");
        Check.Equal(1f, ModifierTabRules.Scale(float.NaN), "Échelle impossible");
        Check.Near(0.45, ModifierTabRules.BackArrowSize(0.5f), 0.001, "Flèche de retour : un peu moins haute que le bandeau");
        Check.Near(0.65, ModifierTabRules.BackArrowSize(30), 0.001, "Flèche de retour : bornée");
        Check.Near(0.5, ModifierTabRules.BackArrowSize(float.NaN), 0.001, "Flèche de retour : mesure impossible");
    }
}
