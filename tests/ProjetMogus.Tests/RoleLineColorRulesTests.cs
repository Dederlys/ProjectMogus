using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProjetMogus.Editions.Artistes;

namespace ProjetMogus.Tests;

/// <summary>
/// Lignes de l'écran des rôles dans la version artistes : fond assombri juste ce qu'il faut,
/// nom presque blanc. Les fonds attendus sont ceux de l'aperçu choisi par l'utilisateur
/// (variante A2, 22 décembre 2026).
/// </summary>
public static class RoleLineColorRulesTests
{
    // Rôle, couleur du rôle, fond attendu de sa ligne.
    private static readonly (string Role, int[] Color, int[] Line)[] Expected =
    {
        ("Shérif", new[] { 248, 205, 70 }, new[] { 97, 80, 27 }),
        ("Adjoint", new[] { 247, 222, 128 }, new[] { 89, 80, 46 }),
        ("Maire", new[] { 32, 77, 66 }, new[] { 32, 77, 66 }),
        ("Ingénieur", new[] { 0, 40, 245 }, new[] { 0, 30, 184 }),
        ("Médecin", new[] { 126, 251, 194 }, new[] { 45, 90, 70 }),
        ("Détective", new[] { 45, 106, 165 }, new[] { 36, 84, 130 }),
        ("Traqueur", new[] { 100, 58, 220 }, new[] { 88, 51, 194 }),
        ("Trappeur", new[] { 110, 153, 67 }, new[] { 64, 89, 39 }),
        ("Échangeur", new[] { 134, 55, 86 }, new[] { 134, 55, 86 }),
        ("Éclaireur", new[] { 238, 229, 190 }, new[] { 86, 82, 68 }),
        ("Faiseur de portails", new[] { 145, 90, 230 }, new[] { 99, 61, 156 }),
        ("Devin gentil", new[] { 255, 255, 0 }, new[] { 84, 84, 0 }),
        ("Bouffon", new[] { 236, 98, 165 }, new[] { 132, 55, 92 }),
        ("Pyromane", new[] { 238, 112, 46 }, new[] { 131, 62, 25 }),
        ("Vautour", new[] { 139, 69, 19 }, new[] { 129, 64, 18 }),
        ("Voleur", new[] { 71, 99, 45 }, new[] { 64, 89, 40 }),
        ("Médium", new[] { 98, 170, 160 }, new[] { 51, 88, 83 }),
        ("Imposteurs", new[] { 255, 25, 25 }, new[] { 166, 16, 16 }),
    };

    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Lignes des rôles : fonds de l'aperçu choisi, rôle par rôle", LinesOfThePreview));
        tests.Add(("Lignes des rôles : une couleur déjà sombre n'est pas touchée", DarkStaysAsIs));
        tests.Add(("Lignes des rôles : aucune ligne au-dessus de sa limite de luminance", NeverAboveLimit));
        tests.Add(("Lignes des rôles : la teinte du rôle est gardée, seule la clarté baisse", HueIsKept));
        tests.Add(("Lignes des rôles : nom presque blanc, avec une pointe de la couleur du rôle", TextNearlyWhite));
        tests.Add(("Lignes des rôles : luminance du blanc, du noir et des couleurs pures", KnownLuminances));
        tests.Add(("Lignes des rôles : chaque couleur de rôle du code a son fond attendu", EveryRoleColorIsCovered));
    }

    private static float Limit(string role) =>
        role == "Ingénieur" ? RoleLineColorRules.SaturatedBlueMaxLuminance : RoleLineColorRules.MaxLuminance;

    // Du nombre de 0 à 1 au nombre de 0 à 255 de l'aperçu, arrondi comme lui (au pair le plus proche).
    private static int ToByte(float component) => (int)MathF.Round(component * 255f, MidpointRounding.ToEven);

    private static void LinesOfThePreview()
    {
        foreach (var (role, color, line) in Expected)
        {
            var (red, green, blue) = RoleLineColorRules.Line(color[0] / 255f, color[1] / 255f, color[2] / 255f, Limit(role));
            Check.Equal($"{line[0]},{line[1]},{line[2]}", $"{ToByte(red)},{ToByte(green)},{ToByte(blue)}", role);
        }
    }

    private static void DarkStaysAsIs()
    {
        Check.Equal(1f, RoleLineColorRules.LineFactor(32 / 255f, 77 / 255f, 66 / 255f, RoleLineColorRules.MaxLuminance), "Maire");
        Check.Equal(1f, RoleLineColorRules.LineFactor(0f, 0f, 0f, RoleLineColorRules.MaxLuminance), "Noir");
        // Le bleu de l'Ingénieur passe la limite ordinaire sans être assombri : d'où sa limite à lui.
        Check.Equal(1f, RoleLineColorRules.LineFactor(0f, 40 / 255f, 245 / 255f, RoleLineColorRules.MaxLuminance), "Ingénieur à la limite ordinaire");
        Check.Near(0.75, RoleLineColorRules.LineFactor(0f, 40 / 255f, 245 / 255f, RoleLineColorRules.SaturatedBlueMaxLuminance), 0.0001, "Ingénieur à sa limite");
    }

    private static void NeverAboveLimit()
    {
        var dice = new Random(2026);
        for (var i = 0; i < 2000; i++)
        {
            var red = (float)dice.NextDouble();
            var green = (float)dice.NextDouble();
            var blue = (float)dice.NextDouble();
            var (lineRed, lineGreen, lineBlue) = RoleLineColorRules.Line(red, green, blue, RoleLineColorRules.MaxLuminance);
            Check.True(RoleLineColorRules.Luminance(lineRed, lineGreen, lineBlue) <= RoleLineColorRules.MaxLuminance + 0.00001f, $"Couleur {red:0.00} ; {green:0.00} ; {blue:0.00}");

            // « Juste ce qu'il faut » : un centième de plus dépasserait la limite.
            var factor = RoleLineColorRules.LineFactor(red, green, blue, RoleLineColorRules.MaxLuminance);
            if (factor < 1f)
            {
                var above = factor + 0.01f;
                Check.True(RoleLineColorRules.Luminance(red * above, green * above, blue * above) > RoleLineColorRules.MaxLuminance, "Un centième de plus dépasse la limite");
            }
        }
    }

    private static void HueIsKept()
    {
        var (red, green, blue) = RoleLineColorRules.Line(248 / 255f, 205 / 255f, 70 / 255f, RoleLineColorRules.MaxLuminance);
        Check.Near(248.0 / 205.0, red / green, 0.0001, "Rapport rouge sur vert");
        Check.Near(205.0 / 70.0, green / blue, 0.0001, "Rapport vert sur bleu");
    }

    private static void TextNearlyWhite()
    {
        Check.Equal((1f, 1f, 1f), RoleLineColorRules.Text(1f, 1f, 1f), "Rôle blanc");
        var (red, green, blue) = RoleLineColorRules.Text(0f, 0f, 0f);
        Check.Near(0.88, red, 0.0001, "Rôle noir : 88 % de blanc");
        Check.Near(0.88, green, 0.0001, "Rôle noir : 88 % de blanc");
        Check.Near(0.88, blue, 0.0001, "Rôle noir : 88 % de blanc");

        // Imposteur : le rouge reste entier, vert et bleu montent presque au blanc.
        var (impostorRed, impostorGreen, _) = RoleLineColorRules.Text(1f, 25 / 255f, 25 / 255f);
        Check.Near(1.0, impostorRed, 0.0001, "Rouge de l'imposteur");
        Check.Near(0.88 + (0.12 * 25 / 255.0), impostorGreen, 0.0001, "Vert de l'imposteur");

        // Lisible sur toutes les lignes : contraste d'au moins 6, au-dessus du minimum de 4,5 des
        // règles d'accessibilité du web (le plus faible est celui du Détective, 6,7).
        foreach (var (role, color, _) in Expected)
        {
            var (lineRed, lineGreen, lineBlue) = RoleLineColorRules.Line(color[0] / 255f, color[1] / 255f, color[2] / 255f, Limit(role));
            var (textRed, textGreen, textBlue) = RoleLineColorRules.Text(color[0] / 255f, color[1] / 255f, color[2] / 255f);
            var contrast = (RoleLineColorRules.Luminance(textRed, textGreen, textBlue) + 0.05f) / (RoleLineColorRules.Luminance(lineRed, lineGreen, lineBlue) + 0.05f);
            Check.True(contrast >= 6f, $"{role} : contraste du nom sur sa ligne {contrast:0.0}");
        }
    }

    private static void KnownLuminances()
    {
        Check.Near(1.0, RoleLineColorRules.Luminance(1f, 1f, 1f), 0.0001, "Blanc");
        Check.Near(0.0, RoleLineColorRules.Luminance(0f, 0f, 0f), 0.0001, "Noir");
        Check.Near(0.2126, RoleLineColorRules.Luminance(1f, 0f, 0f), 0.0001, "Rouge pur");
        Check.Near(0.7152, RoleLineColorRules.Luminance(0f, 1f, 0f), 0.0001, "Vert pur");
        Check.Near(0.0722, RoleLineColorRules.Luminance(0f, 0f, 1f), 0.0001, "Bleu pur");
        Check.Near(0.2140, RoleLineColorRules.Luminance(0.5f, 0.5f, 0.5f), 0.001, "Gris moyen");
    }

    // Un rôle ajouté ou recoloré doit recevoir sa ligne dans le tableau ci-dessus (et un coup d'œil en jeu).
    private static void EveryRoleColorIsCovered()
    {
        var declared = new Regex(@"static readonly Color Color = new Color32\((\d+), (\d+), (\d+), 255\);");
        var known = Expected.Select(item => $"{item.Color[0]},{item.Color[1]},{item.Color[2]}").ToHashSet();
        var found = 0;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(EditionFiles.Root(), "Features", "Roles"), "*Role.cs", SearchOption.AllDirectories))
        {
            var match = declared.Match(File.ReadAllText(file));
            if (!match.Success) continue;

            found++;
            var color = $"{match.Groups[1].Value},{match.Groups[2].Value},{match.Groups[3].Value}";
            Check.True(known.Contains(color), $"{Path.GetFileName(file)} : couleur {color} sans fond attendu dans RoleLineColorRulesTests");
        }

        Check.True(found >= 24, $"Couleurs de rôle trouvées dans le code : {found}");
    }
}
