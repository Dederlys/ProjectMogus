using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace ProjetMogus.Tests;

/// <summary>
/// Lecture d'un fichier PNG pour les tests, sans bibliothèque : taille, et opacité de chaque
/// point. Lit les formats des images du mod : couleurs avec opacité (images d'origine, images
/// exportées par l'utilisateur) et palette (PNG d'OpenMoji, repris tels quels), sans
/// entrelacement ; le dit clairement pour tout autre fichier.
/// </summary>
public sealed class PngReader
{
    private PngReader(int width, int height, byte[] alpha)
    {
        Width = width;
        Height = height;
        Alpha = alpha;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Opacité de chaque point, ligne par ligne depuis le haut.</summary>
    public byte[] Alpha { get; }

    /// <summary>Taille d'un fichier PNG, lue dans son en-tête (tous formats).</summary>
    public static (int Width, int Height) Size(string path)
    {
        var header = new byte[24];
        using var file = File.OpenRead(path);
        if (file.Read(header, 0, header.Length) < header.Length) throw new InvalidDataException($"{path} : trop court pour un PNG.");
        return (BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20)));
    }

    public static PngReader Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var width = 0;
        var height = 0;
        var depth = 0;
        var kindOfColor = 0;
        var paletteAlpha = Array.Empty<byte>();
        var hasTransparentColor = false;
        using var packed = new MemoryStream();
        for (var position = 8; position + 8 <= bytes.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(position));
            var kind = System.Text.Encoding.ASCII.GetString(bytes, position + 4, 4);
            var data = bytes.AsSpan(position + 8, length);
            if (kind == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                depth = data[8];
                kindOfColor = data[9];
                var known = kindOfColor switch
                {
                    3 => depth is 1 or 2 or 4 or 8,
                    0 or 2 or 4 or 6 => depth is 8 or 16,
                    _ => false,
                };
                if (!known || data[12] != 0)
                {
                    throw new NotSupportedException($"{path} : format PNG non lu par les tests (profondeur {depth}, type {kindOfColor}, entrelacement {data[12]}).");
                }
            }
            else if (kind == "tRNS")
            {
                // Palette : l'opacité de chaque couleur. Autres formats : une couleur déclarée transparente.
                if (kindOfColor == 3) paletteAlpha = data.ToArray();
                else hasTransparentColor = true;
            }
            else if (kind == "IDAT")
            {
                packed.Write(data);
            }

            position += 12 + length;
        }

        packed.Position = 0;
        using var unpacked = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionMode.Decompress)) zlib.CopyTo(unpacked);
        var lines = unpacked.ToArray();

        if (hasTransparentColor)
        {
            throw new NotSupportedException($"{path} : PNG sans opacité par point (une couleur déclarée transparente), non lu par les tests.");
        }

        // Composants par point : gris 1, couleurs 3, palette 1 (un numéro de couleur), plus l'opacité pour les types 4 et 6.
        var channels = kindOfColor switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, _ => 4 };
        var bitsPerPoint = channels * depth;
        var bytesPerPoint = Math.Max(1, bitsPerPoint / 8);
        var stride = ((width * bitsPerPoint) + 7) / 8;
        var previous = new byte[stride];
        var current = new byte[stride];
        var alpha = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            var start = y * (stride + 1);
            var filter = lines[start];
            for (var x = 0; x < stride; x++)
            {
                var left = x >= bytesPerPoint ? current[x - bytesPerPoint] : 0;
                var up = previous[x];
                var upLeft = x >= bytesPerPoint ? previous[x - bytesPerPoint] : 0;
                var predicted = filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, upLeft),
                    _ => throw new InvalidDataException($"{path} : filtre de ligne {filter} inconnu."),
                };
                current[x] = (byte)(lines[start + 1 + x] + predicted);
            }

            for (var x = 0; x < width; x++)
            {
                alpha[(y * width) + x] = kindOfColor switch
                {
                    // Opacité : dernier composant du point ; sur 16 bits, son octet de poids fort.
                    4 or 6 => current[(x * bytesPerPoint) + ((channels - 1) * (depth / 8))],
                    3 => PaletteAlpha(paletteAlpha, PaletteIndex(current, x, depth)),
                    _ => (byte)255,
                };
            }

            (previous, current) = (current, previous);
        }

        return new PngReader(width, height, alpha);
    }

    // Numéro de couleur du point x d'une ligne à palette : 1, 2, 4 ou 8 bits, les premiers à gauche dans l'octet.
    private static int PaletteIndex(byte[] line, int x, int depth)
    {
        var bit = x * depth;
        var shift = 8 - depth - (bit % 8);
        return (line[bit / 8] >> shift) & ((1 << depth) - 1);
    }

    // Une couleur de palette sans opacité déclarée est opaque.
    private static byte PaletteAlpha(byte[] paletteAlpha, int index) => index < paletteAlpha.Length ? paletteAlpha[index] : (byte)255;

    private static int Paeth(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var byLeft = Math.Abs(estimate - left);
        var byUp = Math.Abs(estimate - up);
        var byUpLeft = Math.Abs(estimate - upLeft);
        return byLeft <= byUp && byLeft <= byUpLeft ? left : byUp <= byUpLeft ? up : upLeft;
    }
}
