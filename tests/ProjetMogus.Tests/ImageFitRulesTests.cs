using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProjetMogus.Editions.Artistes;
using ProjetMogus.Ui;

namespace ProjetMogus.Tests;

/// <summary>
/// Taille des images de la version artistes : chacune tient à l'écran la place de l'image
/// d'origine, quelles que soient la taille et les marges de son fichier.
/// </summary>
public static class ImageFitRulesTests
{
    public static void Register(List<(string Name, Action Run)> tests)
    {
        tests.Add(("Taille des images : un dessin de 256 points prend la place d'un bouton de 112", ButtonKeepsItsSize));
        tests.Add(("Taille des images : le sang, carré au lieu de 48 x 36, garde la taille de la goutte", BloodIgnoresItsMargin));
        tests.Add(("Taille des images : le décalage du dessin d'origine est repris (moitiés du cœur)", OffsetIsKept));
        tests.Add(("Taille des images : un dessin plus large que le cadre n'est jamais coupé", NeverCut));
        tests.Add(("Taille des images : un dessin poussé hors du cadre est ramené au bord", PushedBackInside));
        tests.Add(("Taille des images : densité de moitié, taille double (icône de l'Échangeur)", HalfDensity));
        tests.Add(("Taille des images : dessin ou référence vides refusés", EmptyRefused));
        tests.Add(("Images d'origine : chaque mesure est celle du fichier de la version IA", FramesMatchFiles));
        tests.Add(("Images d'origine : chaque image d'artiste prête trouve sa place dans le cadre d'origine", ArtistFilesFit));
    }

    private static void ButtonKeepsItsSize()
    {
        // Bouton « Allumer » : dessin d'origine de 75 x 101 dans 112 x 112 ; fichier d'artiste de 246 x 246.
        var reference = new ImageFrame(112, 112, 75, 101, 0.5f, -0.5f);
        var fit = ImageFitRules.Fit(246, 246, reference, 100f);

        // Plus grand côté du dessin : 1,01 unité dans les deux versions.
        Check.Near(1.01, 246 / fit.PixelsPerUnit, 0.001, "Hauteur du dessin à l'écran");
        // Cadre : 1,12 unité, comme l'image d'origine.
        Check.Near(1.12, fit.CanvasWidth / fit.PixelsPerUnit, 0.01, "Largeur du cadre à l'écran");
        Check.Near(1.12, fit.CanvasHeight / fit.PixelsPerUnit, 0.01, "Hauteur du cadre à l'écran");
        Check.True(fit.DrawnX >= 0 && fit.DrawnX + 246 <= fit.CanvasWidth, "Dessin dans le cadre en largeur");
        Check.True(fit.DrawnY >= 0 && fit.DrawnY + 246 <= fit.CanvasHeight, "Dessin dans le cadre en hauteur");
    }

    private static void BloodIgnoresItsMargin()
    {
        // Goutte d'origine : 41 x 26 dans 48 x 36. Fichier d'artiste : 256 x 256, dessin de 241 x 156.
        var reference = new ImageFrame(48, 36, 41, 26, 0.5f, -3f);
        var fit = ImageFitRules.Fit(241, 156, reference, 100f);

        Check.Near(0.41, 241 / fit.PixelsPerUnit, 0.001, "Largeur de la goutte à l'écran");
        Check.Near(0.265, 156 / fit.PixelsPerUnit, 0.01, "Hauteur de la goutte à l'écran");
        Check.Near(0.48, fit.CanvasWidth / fit.PixelsPerUnit, 0.005, "Largeur du cadre à l'écran");
        Check.Near(0.36, fit.CanvasHeight / fit.PixelsPerUnit, 0.005, "Hauteur du cadre à l'écran");
    }

    private static void OffsetIsKept()
    {
        // Moitié gauche du cœur : dessin de 74 x 120 dans 134 x 126, centre 27 points à gauche du centre.
        var reference = new ImageFrame(134, 126, 74, 120, -27f, -1f);
        var fit = ImageFitRules.Fit(148, 240, reference, 100f);

        Check.Near(200.0, fit.PixelsPerUnit, 0.001, "Deux fois plus dense");
        var centre = fit.DrawnX + (148 / 2f) - (fit.CanvasWidth / 2f);
        Check.Near(-54.0, centre, 1.0, "Centre du dessin : 27 points d'origine à gauche, soit 54 ici");
    }

    private static void NeverCut()
    {
        // Boîte posée d'origine : 73 x 83 dans 80 x 92. Un dessin carré de 60 x 60 serait plus large que le cadre (58).
        var reference = new ImageFrame(80, 92, 73, 83, 0.5f, 1.5f);
        var fit = ImageFitRules.Fit(60, 60, reference, 100f);

        Check.Equal(60, fit.CanvasWidth, "La toile s'élargit au dessin");
        Check.Equal(0, fit.DrawnX, "Dessin au bord gauche");
        Check.True(fit.DrawnY >= 0 && fit.DrawnY + 60 <= fit.CanvasHeight, "Dessin entier en hauteur");
    }

    private static void PushedBackInside()
    {
        // Dessin d'origine collé au bord droit : un dessin plus large à cet endroit reste dans la toile.
        var reference = new ImageFrame(100, 100, 40, 80, 30f, 0f);
        var fit = ImageFitRules.Fit(80, 80, reference, 100f);

        Check.Equal(100, fit.CanvasWidth, "Toile au cadre d'origine");
        Check.Equal(20, fit.DrawnX, "Dessin ramené au bord droit");
    }

    private static void HalfDensity()
    {
        var reference = new ImageFrame(56, 56, 54, 54, 1f, -1f);
        var fit = ImageFitRules.Fit(237, 237, reference, 50f);
        Check.Near(1.08, 237 / fit.PixelsPerUnit, 0.001, "Dessin de 54 points à 50 par unité : 1,08 unité");
    }

    private static void EmptyRefused()
    {
        var reference = new ImageFrame(112, 112, 75, 101, 0f, 0f);
        Check.True(Throws(() => ImageFitRules.Fit(0, 10, reference, 100f)), "Dessin vide");
        Check.True(Throws(() => ImageFitRules.Fit(10, 10, new ImageFrame(112, 112, 0, 0, 0f, 0f), 100f)), "Référence vide");
        Check.True(Throws(() => ImageFitRules.Fit(10, 10, reference, 0f)), "Densité nulle");
    }

    private static void FramesMatchFiles()
    {
        var files = EditionFiles.Files(EditionFiles.Ai).Where(file => file.EndsWith(".png", StringComparison.Ordinal)).ToList();
        Check.True(files.Count > 0, "Aucune image dans Resources/IA");
        Check.Equal(files.Count, OriginalFrames.Names.Count(), "Images mesurées");

        foreach (var file in files)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var frame = OriginalFrames.Of(name) ?? throw new InvalidOperationException($"{name} : image d'origine non mesurée dans OriginalFrames.");
            Check.Equal(Measure(file), frame, name);
        }
    }

    private static void ArtistFilesFit()
    {
        foreach (var file in EditionFiles.Files(EditionFiles.Artists).Where(file => file.EndsWith(".png", StringComparison.Ordinal)))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var drawn = Measure(file);
            // Seules les images qui remplacent une image d'origine du même nom passent par ce réglage.
            if (OriginalFrames.Of(name) is not { } reference) continue;

            var fit = ImageFitRules.Fit(drawn.DrawnWidth, drawn.DrawnHeight, reference, 100f);
            var side = Math.Max(drawn.DrawnWidth, drawn.DrawnHeight) / fit.PixelsPerUnit;
            Check.Near(Math.Max(reference.DrawnWidth, reference.DrawnHeight) / 100.0, side, 0.001, $"{name} : plus grand côté du dessin à l'écran");
            Check.True(fit.DrawnX >= 0 && fit.DrawnX + drawn.DrawnWidth <= fit.CanvasWidth, $"{name} : dessin entier en largeur");
            Check.True(fit.DrawnY >= 0 && fit.DrawnY + drawn.DrawnHeight <= fit.CanvasHeight, $"{name} : dessin entier en hauteur");
        }
    }

    /// <summary>Cadre et dessin d'un fichier, mesurés comme l'a été OriginalFrames et comme le fait le mod au chargement.</summary>
    private static ImageFrame Measure(string file)
    {
        var image = PngReader.Read(file);
        int left = image.Width, right = -1, top = image.Height, bottom = -1;
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                if (image.Alpha[(y * image.Width) + x] <= ImageFitRules.DrawnAlpha) continue;

                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }

        Check.True(right >= left, $"{Path.GetFileName(file)} : image entièrement transparente");
        var width = right - left + 1;
        var height = bottom - top + 1;
        return new ImageFrame(
            image.Width, image.Height, width, height,
            ((left + right + 1) / 2f) - (image.Width / 2f),
            (image.Height / 2f) - ((top + bottom + 1) / 2f));
    }

    private static bool Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }
}
