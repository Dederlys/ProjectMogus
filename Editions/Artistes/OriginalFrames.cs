using System.Collections.Generic;
using ProjetMogus.Ui;

namespace ProjetMogus.Editions.Artistes;

/// <summary>
/// Cadre et dessin de chaque image d'origine du mod (celles de la version IA) : la version
/// artistes s'en sert pour montrer ses propres images à la même taille et au même endroit, sans
/// retoucher aucun fichier (voir <see cref="ImageFitRules"/>).
/// </summary>
/// <remarks>
/// Mesuré une fois sur les fichiers de Resources\IA : taille du fichier, puis boîte des points
/// d'opacité supérieure à <see cref="ImageFitRules.DrawnAlpha"/> et écart de son centre au centre
/// du fichier (vers la droite, vers le haut). Ces fichiers ne changent plus ; un test relit
/// chacun et compare (OriginalFramesTests).
/// </remarks>
public static class OriginalFrames
{
    private static readonly Dictionary<string, ImageFrame> Table = new()
    {
        ["Allumer"] = new ImageFrame(112, 112, 75, 101, 0.5f, -0.5f),
        ["Ame"] = new ImageFrame(160, 232, 135, 206, -1.5f, 3f),
        ["Arroser"] = new ImageFrame(112, 112, 84, 79, 7f, -7.5f),
        ["Boite"] = new ImageFrame(112, 112, 97, 109, 0.5f, -0.5f),
        ["BoiteCarte"] = new ImageFrame(80, 92, 73, 83, 0.5f, 1.5f),
        ["Bombe"] = new ImageFrame(112, 112, 99, 111, 3.5f, 0.5f),
        ["BombeCarte"] = new ImageFrame(72, 76, 61, 68, 1.5f, -2f),
        ["Bouclier"] = new ImageFrame(112, 112, 75, 94, 0.5f, -2f),
        ["ChagrinBulle"] = new ImageFrame(244, 216, 236, 209, 0f, 0.5f),
        ["ChagrinCoeur"] = new ImageFrame(134, 126, 128, 120, 0f, -1f),
        ["ChagrinCoeurDroit"] = new ImageFrame(134, 126, 74, 120, 27f, -1f),
        ["ChagrinCoeurGauche"] = new ImageFrame(134, 126, 74, 120, -27f, -1f),
        ["ChagrinLarme"] = new ImageFrame(32, 44, 28, 41, 0f, 0.5f),
        ["ChangerRole"] = new ImageFrame(112, 112, 101, 103, 0.5f, -0.5f),
        ["Cible"] = new ImageFrame(56, 56, 56, 56, 0f, 0f),
        ["Desamorcer"] = new ImageFrame(112, 112, 103, 111, 1.5f, 0.5f),
        ["Dezoom"] = new ImageFrame(112, 112, 105, 105, 0.5f, -0.5f),
        ["Echanger"] = new ImageFrame(56, 56, 54, 54, 1f, -1f),
        ["Echantillon"] = new ImageFrame(112, 112, 106, 106, 1f, -1f),
        ["Empreinte"] = new ImageFrame(40, 40, 29, 35, 0.5f, -1.5f),
        ["Explosion"] = new ImageFrame(220, 220, 211, 211, 0.5f, -0.5f),
        ["FinPartie"] = new ImageFrame(112, 112, 105, 105, 0.5f, -0.5f),
        ["Fleche"] = new ImageFrame(64, 64, 53, 53, 2.5f, -0.5f),
        ["IconeAvis"] = new ImageFrame(112, 112, 82, 102, 0f, 0f),
        ["IconeBalance"] = new ImageFrame(112, 112, 112, 102, 0f, -1f),
        ["IconeBonnet"] = new ImageFrame(112, 112, 112, 97, 0f, 7.5f),
        ["IconeCercueil"] = new ImageFrame(112, 112, 82, 106, 0f, 0f),
        ["IconeCoeur"] = new ImageFrame(112, 112, 104, 99, 0f, 2.5f),
        ["IconeDevinGentil"] = new ImageFrame(112, 112, 112, 112, 0f, 0f),
        ["IconeDevinMal"] = new ImageFrame(112, 112, 112, 112, 0f, 0f),
        ["IconeEtoile"] = new ImageFrame(112, 112, 110, 106, 0f, 3f),
        ["IconeFondu"] = new ImageFrame(112, 112, 80, 98, -7f, 0f),
        ["IconeGoutte"] = new ImageFrame(112, 112, 74, 107, 0f, 0.5f),
        ["IconeHamecon"] = new ImageFrame(112, 112, 97, 108, 3.5f, 2f),
        ["IconeLampe"] = new ImageFrame(112, 112, 106, 96, -1f, 2f),
        ["IconeLoupe"] = new ImageFrame(112, 112, 100, 100, 3f, -3f),
        ["IconePiege"] = new ImageFrame(112, 112, 109, 66, 0.5f, -12f),
        ["IconeUrne"] = new ImageFrame(112, 112, 102, 98, 0f, 0f),
        ["IconeVoler"] = new ImageFrame(112, 112, 103, 54, 0.5f, 2f),
        ["Interroger"] = new ImageFrame(112, 112, 93, 107, 1.5f, -2.5f),
        ["Lacher"] = new ImageFrame(112, 112, 85, 107, 0.5f, -2.5f),
        ["Lumieres"] = new ImageFrame(112, 112, 95, 99, 0.5f, -0.5f),
        ["Manger"] = new ImageFrame(112, 112, 93, 82, 0.5f, -1f),
        ["Menottes"] = new ImageFrame(112, 112, 109, 80, 0.5f, -3f),
        ["Morph"] = new ImageFrame(112, 112, 106, 106, 1f, -1f),
        ["Ninja"] = new ImageFrame(112, 112, 99, 98, 0.5f, -1f),
        ["Piege"] = new ImageFrame(112, 112, 105, 64, 0.5f, -12f),
        ["PiegeLoup"] = new ImageFrame(100, 72, 90, 54, 1f, -8f),
        ["Portail"] = new ImageFrame(112, 112, 105, 60, 0.5f, -7f),
        ["PortailEntrer"] = new ImageFrame(112, 112, 105, 102, 0.5f, -5f),
        ["Reparer"] = new ImageFrame(112, 112, 88, 88, 1f, -1f),
        ["Sang"] = new ImageFrame(48, 36, 41, 26, 0.5f, -3f),
        ["TirSherif"] = new ImageFrame(112, 112, 111, 111, 0.5f, -0.5f),
        ["TraceNinja"] = new ImageFrame(240, 140, 212, 122, 5f, -2f),
        ["Trainer"] = new ImageFrame(112, 112, 100, 97, 3f, -3.5f),
        ["Traquer"] = new ImageFrame(112, 112, 75, 99, 0.5f, -1.5f),
        ["TraquerCorps"] = new ImageFrame(112, 112, 97, 97, 0.5f, -0.5f),
        ["Voler"] = new ImageFrame(112, 112, 100, 51, 1f, 1.5f),
        ["Zoom"] = new ImageFrame(112, 112, 105, 105, 0.5f, -0.5f),
    };

    /// <summary>Noms des images d'origine mesurées.</summary>
    public static IEnumerable<string> Names => Table.Keys;

    /// <summary>Cadre de l'image d'origine de ce nom ; nul si elle n'existe pas dans la version IA.</summary>
    public static ImageFrame? Of(string name) => Table.TryGetValue(name, out var frame) ? frame : null;
}
