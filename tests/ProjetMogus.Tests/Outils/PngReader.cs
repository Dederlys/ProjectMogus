using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace ProjetMogus.Tests;

/// <summary>
/// Lecture d'un fichier PNG pour les tests, sans bibliothèque : taille, et opacité de chaque
/// point. Ne lit que le format des images du mod (8 bits par composant, rouge vert bleu et
/// opacité, sans entrelacement) et le dit clairement pour tout autre fichier.
/// </summary>
public sealed class PngReader
{
    private const int BytesPerPoint = 4;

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
                if (data[8] != 8 || data[9] != 6 || data[12] != 0)
                {
                    throw new NotSupportedException($"{path} : format PNG non lu par les tests (profondeur {data[8]}, type {data[9]}, entrelacement {data[12]}).");
                }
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

        var stride = width * BytesPerPoint;
        var previous = new byte[stride];
        var current = new byte[stride];
        var alpha = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            var start = y * (stride + 1);
            var filter = lines[start];
            for (var x = 0; x < stride; x++)
            {
                var left = x >= BytesPerPoint ? current[x - BytesPerPoint] : 0;
                var up = previous[x];
                var upLeft = x >= BytesPerPoint ? previous[x - BytesPerPoint] : 0;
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

            for (var x = 0; x < width; x++) alpha[(y * width) + x] = current[(x * BytesPerPoint) + 3];
            (previous, current) = (current, previous);
        }

        return new PngReader(width, height, alpha);
    }

    private static int Paeth(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var byLeft = Math.Abs(estimate - left);
        var byUp = Math.Abs(estimate - up);
        var byUpLeft = Math.Abs(estimate - upLeft);
        return byLeft <= byUp && byLeft <= byUpLeft ? left : byUp <= byUpLeft ? up : upLeft;
    }
}
