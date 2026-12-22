using System;
using System.IO;
using System.Reflection;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace ProjetMogus.Ui;

/// <summary>
/// Image d'artiste embarquée dans la DLL, montrée à la taille et à la place de l'image d'origine
/// qu'elle remplace (<see cref="ImageFitRules"/>) : toutes celles de la version artistes, et les
/// feuilles du Ninja dans les deux versions. Le fichier n'est jamais retouché : il est
/// relu tel quel, et c'est la toile sur laquelle il est posé en mémoire qui a le cadre de
/// l'image d'origine.
/// </summary>
/// <remarks>
/// Faite au premier usage puis gardée. Si le fichier manque (version d'essai incomplète) ou ne
/// se lit pas, une ligne d'erreur part au journal et l'image est vide, au bon cadre : rien ne
/// plante, le bouton ou l'objet n'a simplement pas de dessin.
/// </remarks>
internal sealed class FittedImage : LoadableAsset<Sprite>
{
    private readonly string _resource;
    private readonly Assembly _assembly;
    private readonly ImageFrame _reference;
    private readonly float _referencePixelsPerUnit;

    /// <param name="resource">Nom de la ressource embarquée.</param>
    /// <param name="reference">Cadre et dessin de l'image d'origine dont elle prend la place.</param>
    /// <param name="referencePixelsPerUnit">Points par unité auxquels l'image d'origine est affichée.</param>
    public FittedImage(string resource, Assembly assembly, ImageFrame reference, float referencePixelsPerUnit)
    {
        _resource = resource;
        _assembly = assembly;
        _reference = reference;
        _referencePixelsPerUnit = referencePixelsPerUnit;
    }

    public override Sprite LoadAsset()
    {
        if (LoadedAsset != null) return LoadedAsset;

        Sprite? made = null;
        try
        {
            made = Build();
        }
        catch (Exception exception)
        {
            ProjetMogusPlugin.Logger.LogError($"Image « {_resource} » : impossible de la préparer, elle ne sera pas montrée : {exception}");
        }

        LoadedAsset = made != null ? made : Empty();
        return LoadedAsset;
    }

    private Sprite? Build()
    {
        byte[] bytes;
        using (var stream = _assembly.GetManifestResourceStream(_resource))
        {
            if (stream == null)
            {
                ProjetMogusPlugin.Logger.LogError(
                    $"Image « {_resource} » : absente de cette DLL (version artistes incomplète ?), elle ne sera pas montrée.");
                return null;
            }

            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            bytes = memory.ToArray();
        }

        var file = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(file, bytes, false))
            {
                ProjetMogusPlugin.Logger.LogError($"Image « {_resource} » : fichier illisible, elle ne sera pas montrée.");
                return null;
            }

            var width = file.width;
            var height = file.height;
            var points = file.GetPixels32();

            // Boîte du dessin : les points assez opaques (lignes comptées depuis le bas).
            int left = width, right = -1, bottom = height, top = -1;
            for (var y = 0; y < height; y++)
            {
                var row = y * width;
                for (var x = 0; x < width; x++)
                {
                    if (points[row + x].a <= ImageFitRules.DrawnAlpha) continue;

                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < bottom) bottom = y;
                    if (y > top) top = y;
                }
            }

            if (right < left || top < bottom)
            {
                ProjetMogusPlugin.Logger.LogError($"Image « {_resource} » : entièrement transparente, elle ne sera pas montrée.");
                return null;
            }

            var drawnWidth = right - left + 1;
            var drawnHeight = top - bottom + 1;
            var fit = ImageFitRules.Fit(drawnWidth, drawnHeight, _reference, _referencePixelsPerUnit);

            // Le fichier est posé sur une toile vide au cadre de l'image d'origine, son dessin à la
            // place voulue. Ses marges suivent, tant qu'elles tiennent dans la toile.
            var shiftX = fit.DrawnX - left;
            var shiftY = fit.DrawnY - bottom;
            var canvas = new Color32[fit.CanvasWidth * fit.CanvasHeight];
            var fromX = Math.Max(0, -shiftX);
            var toX = Math.Min(width, fit.CanvasWidth - shiftX);
            var fromY = Math.Max(0, -shiftY);
            var toY = Math.Min(height, fit.CanvasHeight - shiftY);
            for (var y = fromY; y < toY; y++)
            {
                var source = y * width;
                var target = ((y + shiftY) * fit.CanvasWidth) + shiftX;
                for (var x = fromX; x < toX; x++) canvas[target + x] = points[source + x];
            }

            // Avec ses réductions (calculées par le moteur du jeu à l'affichage, comme pour toute
            // image d'un jeu) : un fichier de 256 ou de 618 points est montré trois à six fois plus
            // petit, et sans elles ses bords scintilleraient quand la caméra bouge.
            var texture = new Texture2D(fit.CanvasWidth, fit.CanvasHeight, TextureFormat.RGBA32, true)
            {
                name = _resource,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                // Sans cela, le jeu décharge l'image au changement de scène.
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(canvas);
            texture.Apply(true, true);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, fit.CanvasWidth, fit.CanvasHeight),
                new Vector2(0.5f, 0.5f),
                fit.PixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            sprite.name = _resource;
            sprite.hideFlags = HideFlags.HideAndDontSave;

            ProjetMogusPlugin.Logger.LogInfo(
                $"Image « {_resource} » : fichier de {width} x {height}, dessin de {drawnWidth} x {drawnHeight} ; " +
                $"montrée à {fit.PixelsPerUnit:0} points par unité dans un cadre de {fit.CanvasWidth} x {fit.CanvasHeight}, " +
                $"pour tenir la place de l'image d'origine (cadre {_reference.Width} x {_reference.Height}, " +
                $"dessin {_reference.DrawnWidth} x {_reference.DrawnHeight}, {_referencePixelsPerUnit:0} points par unité).");
            return sprite;
        }
        finally
        {
            // Le fichier relu ne sert plus : seule la toile est gardée.
            UnityEngine.Object.Destroy(file);
        }
    }

    // Image vide au cadre de l'image d'origine : le code qui lit sa taille trouve la bonne.
    private Sprite Empty()
    {
        var texture = new Texture2D(_reference.Width, _reference.Height, TextureFormat.RGBA32, false)
        {
            name = _resource + " (vide)",
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(new Color32[_reference.Width * _reference.Height]);
        texture.Apply(false, true);

        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, _reference.Width, _reference.Height),
            new Vector2(0.5f, 0.5f),
            _referencePixelsPerUnit,
            0,
            SpriteMeshType.FullRect);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
