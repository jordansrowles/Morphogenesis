using System.Buffers.Binary;
using System.IO.Compression;
using Rowles.Morphogenesis.Experiments.Tool.Import;
using Xunit;

namespace Rowles.Morphogenesis.Experiments.Tests;

public sealed class PngLabelImageTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(4, 3)]
    [InlineData(8, 0)]
    [InlineData(8, 3)]
    [InlineData(16, 0)]
    public void Raw_values_are_read_with_every_filter(int bitDepth, int colourType)
    {
        const int width = 13;
        const int height = 10;
        int[] values = [.. Enumerable.Range(0, width * height).Select(index => index * 7919 % (1 << bitDepth))];

        PngLabelImage image = PngLabelImage.Decode(Encode(values, width, height, bitDepth, colourType));

        Assert.Equal((width, height), (image.Width, image.Height));
        Assert.Equal(values, image.Values);
    }

    [Theory]
    [InlineData(8, 2, 0)]
    [InlineData(8, 6, 0)]
    [InlineData(3, 0, 0)]
    [InlineData(8, 0, 1)]
    public void Unsupported_formats_are_rejected(int bitDepth, int colourType, int interlace) =>
        Assert.Throws<InvalidDataException>(() =>
            PngLabelImage.Decode(Encode([1, 2, 3, 4], 2, 2, 8, 0, header => (header[8], header[9], header[12]) = ((byte)bitDepth, (byte)colourType, (byte)interlace))));

    [Fact]
    public void Damaged_files_are_rejected()
    {
        byte[] file = Encode([1, 2, 3, 4], 2, 2, 8, 0);

        for (int length = 0; length < file.Length; length++)
        {
            Assert.Throws<InvalidDataException>(() => PngLabelImage.Decode(file.AsSpan(0, length)));
        }

        Assert.Throws<InvalidDataException>(() => PngLabelImage.Decode(Encode([1, 2, 3, 4], 2, 2, 8, 0, header => header[7] = 9)));
    }

    private static byte[] Encode(
        int[] values, int width, int height, int bitDepth, int colourType, Action<byte[]>? changeHeader = null)
    {
        int stride = ((width * bitDepth) + 7) / 8;
        int distance = Math.Max(1, bitDepth / 8);
        byte[] raw = new byte[stride * height];
        for (int index = 0; index < values.Length; index++)
        {
            int bit = ((index / width) * stride * 8) + (index % width * bitDepth);
            if (bitDepth == 16)
            {
                BinaryPrimitives.WriteUInt16BigEndian(raw.AsSpan(bit / 8), (ushort)values[index]);
            }
            else
            {
                raw[bit / 8] |= (byte)(values[index] << (8 - bitDepth - (bit % 8)));
            }
        }

        using MemoryStream compressed = new();
        using (ZLibStream stream = new(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            for (int y = 0; y < height; y++)
            {
                int filter = y % 5;
                stream.WriteByte((byte)filter);
                for (int index = 0; index < stride; index++)
                {
                    int left = index >= distance ? raw[(y * stride) + index - distance] : 0;
                    int above = y > 0 ? raw[((y - 1) * stride) + index] : 0;
                    int aboveLeft = index >= distance && y > 0 ? raw[((y - 1) * stride) + index - distance] : 0;
                    int estimate = left + above - aboveLeft;
                    int[] paeth = [left, above, aboveLeft];
                    int prediction = filter switch
                    {
                        1 => left,
                        2 => above,
                        3 => (left + above) / 2,
                        4 => paeth.MinBy(candidate => Math.Abs(estimate - candidate)),
                        _ => 0
                    };
                    stream.WriteByte((byte)(raw[(y * stride) + index] - prediction));
                }
            }
        }

        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = (byte)bitDepth;
        header[9] = (byte)colourType;
        changeHeader?.Invoke(header);
        return
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
            .. Chunk("IHDR"u8, header), .. Chunk("IDAT"u8, compressed.ToArray()), .. Chunk("IEND"u8, [])
        ];
    }

    private static byte[] Chunk(ReadOnlySpan<byte> type, byte[] data)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        return [.. length, .. type, .. data, 0, 0, 0, 0];
    }
}
