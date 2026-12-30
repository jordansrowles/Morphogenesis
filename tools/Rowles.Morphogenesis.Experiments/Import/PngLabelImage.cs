using System.Buffers.Binary;
using System.IO.Compression;

namespace Rowles.Morphogenesis.Experiments.Tool.Import;

/// <summary>
/// Reads the raw values of a greyscale or palette PNG. Labels are identifiers, so the values must not pass through
/// colour conversion.
/// </summary>
internal sealed class PngLabelImage
{
    private const int MaximumPixels = 100_000_000;
    private static ReadOnlySpan<byte> Signature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private PngLabelImage(int width, int height, int[] values)
    {
        Width = width;
        Height = height;
        Values = values;
    }

    internal int Width { get; }

    internal int Height { get; }

    internal int[] Values { get; }

    internal static PngLabelImage Read(string path)
    {
        try
        {
            return Decode(File.ReadAllBytes(path));
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"Cannot read labels from '{path}'. {exception.Message}", exception);
        }
    }

    internal static PngLabelImage Decode(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(Signature))
        {
            throw new InvalidDataException("The file is not a PNG image.");
        }

        ReadOnlySpan<byte> rest = file[Signature.Length..];
        Header? header = null;
        using MemoryStream compressed = new();
        while (true)
        {
            if (rest.Length < 12 || BinaryPrimitives.ReadUInt32BigEndian(rest) > (uint)(rest.Length - 12))
            {
                throw new InvalidDataException("The PNG file is incomplete.");
            }

            int length = BinaryPrimitives.ReadInt32BigEndian(rest);
            ReadOnlySpan<byte> type = rest.Slice(4, 4);
            ReadOnlySpan<byte> data = rest.Slice(8, length);
            if (type.SequenceEqual("IHDR"u8))
            {
                header = ReadHeader(data);
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                compressed.Write(data);
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                break;
            }

            rest = rest[(length + 12)..];
        }

        if (header is null)
        {
            throw new InvalidDataException("The PNG file has no header.");
        }

        compressed.Position = 0;
        return new PngLabelImage(header.Value.Width, header.Value.Height, ReadPixels(compressed, header.Value));
    }

    private static Header ReadHeader(ReadOnlySpan<byte> data)
    {
        if (data.Length != 13)
        {
            throw new InvalidDataException("The PNG header is invalid.");
        }

        Header header = new(
            BinaryPrimitives.ReadInt32BigEndian(data), BinaryPrimitives.ReadInt32BigEndian(data[4..]), data[8]);
        int colourType = data[9];
        if (header.Width < 1 || header.Height < 1 || (long)header.Width * header.Height > MaximumPixels)
        {
            throw new InvalidDataException("The image size is not supported.");
        }

        if (colourType is not (0 or 3))
        {
            throw new InvalidDataException("Labels need a greyscale or palette PNG with one value per pixel. This one stores colour or transparency.");
        }

        if (header.BitDepth is not (1 or 2 or 4 or 8 or 16) || (colourType == 3 && header.BitDepth == 16))
        {
            throw new InvalidDataException("The PNG bit depth is invalid.");
        }

        if (data[10] != 0 || data[11] != 0 || data[12] != 0)
        {
            throw new InvalidDataException("Interlaced PNG images are not supported.");
        }

        return header;
    }

    private static int[] ReadPixels(Stream compressed, Header header)
    {
        int stride = (int)((((long)header.Width * header.BitDepth) + 7) / 8);
        int distance = Math.Max(1, header.BitDepth / 8);
        byte[] previous = new byte[stride];
        byte[] row = new byte[stride];
        int[] values = new int[header.Width * header.Height];
        using ZLibStream stream = new(compressed, CompressionMode.Decompress);
        for (int y = 0; y < header.Height; y++)
        {
            int filter = stream.ReadByte();
            if (filter < 0 || stream.ReadAtLeast(row, stride, throwOnEndOfStream: false) != stride)
            {
                throw new InvalidDataException("The PNG file has too few pixels.");
            }

            RemoveFilter(filter, row, previous, distance);
            for (int x = 0; x < header.Width; x++)
            {
                values[(y * header.Width) + x] = header.BitDepth switch
                {
                    16 => BinaryPrimitives.ReadUInt16BigEndian(row.AsSpan(x * 2)),
                    8 => row[x],
                    int depth => (row[x * depth / 8] >> (8 - depth - (x * depth % 8))) & ((1 << depth) - 1)
                };
            }

            (previous, row) = (row, previous);
        }

        return values;
    }

    private static void RemoveFilter(int filter, byte[] row, byte[] previous, int distance)
    {
        for (int index = 0; index < row.Length; index++)
        {
            int left = index >= distance ? row[index - distance] : 0;
            int above = previous[index];
            int aboveLeft = index >= distance ? previous[index - distance] : 0;
            row[index] += (byte)(filter switch
            {
                0 => 0,
                1 => left,
                2 => above,
                3 => (left + above) / 2,
                4 => Predict(left, above, aboveLeft),
                _ => throw new InvalidDataException("The PNG file uses an unknown filter.")
            });
        }
    }

    private static int Predict(int left, int above, int aboveLeft)
    {
        int estimate = left + above - aboveLeft;
        int leftError = Math.Abs(estimate - left);
        int aboveError = Math.Abs(estimate - above);
        int aboveLeftError = Math.Abs(estimate - aboveLeft);
        return leftError <= aboveError && leftError <= aboveLeftError ? left : aboveError <= aboveLeftError ? above : aboveLeft;
    }

    private readonly record struct Header(int Width, int Height, int BitDepth);
}
