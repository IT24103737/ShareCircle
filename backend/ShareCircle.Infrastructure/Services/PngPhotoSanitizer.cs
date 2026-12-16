using System.Buffers.Binary;

namespace ShareCircle.Infrastructure.Services;

internal static class PngPhotoSanitizer
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private static ReadOnlySpan<byte> Signature => [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[]? Sanitize(ReadOnlySpan<byte> input)
    {
        if (input.Length < 57 || input.Length > MaxBytes || !input[..8].SequenceEqual(Signature))
        {
            return null;
        }

        using var clean = new MemoryStream(input.Length);
        clean.Write(Signature);
        var position = 8;
        var hasHeader = false;
        var hasData = false;
        var hasPalette = false;
        var dataEnded = false;
        byte colorType = 0;

        while (position <= input.Length - 12)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(input.Slice(position, 4));
            if (length > input.Length - position - 12)
            {
                return null;
            }

            var chunkSize = checked((int)length + 12);
            var type = input.Slice(position + 4, 4);
            var content = input.Slice(position + 8, (int)length);
            var expectedCrc = BinaryPrimitives.ReadUInt32BigEndian(input.Slice(position + 8 + (int)length, 4));
            if (Crc(input.Slice(position + 4, (int)length + 4)) != expectedCrc ||
                !type.ToArray().All(value => value is >= (byte)'A' and <= (byte)'Z' or >= (byte)'a' and <= (byte)'z'))
            {
                return null;
            }

            var keep = false;
            if (type.SequenceEqual("IHDR"u8))
            {
                if (hasHeader || position != 8 || length != 13 || !ValidHeader(content)) return null;
                hasHeader = true;
                colorType = content[9];
                keep = true;
            }
            else if (type.SequenceEqual("PLTE"u8))
            {
                if (!hasHeader || hasData || hasPalette || length == 0 || length > 768 || length % 3 != 0) return null;
                hasPalette = true;
                keep = true;
            }
            else if (type.SequenceEqual("tRNS"u8))
            {
                if (!hasHeader || hasData || length == 0 || length > 256) return null;
                keep = true;
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                if (!hasHeader || dataEnded || length == 0 || colorType == 3 && !hasPalette) return null;
                hasData = true;
                keep = true;
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                if (!hasData || length != 0 || position + chunkSize != input.Length) return null;
                clean.Write(input.Slice(position, chunkSize));
                return clean.ToArray();
            }
            else if ((type[0] & 0x20) == 0)
            {
                // Unknown critical chunks can change how the image is interpreted.
                return null;
            }

            if (hasData && !type.SequenceEqual("IDAT"u8)) dataEnded = true;
            if (keep) clean.Write(input.Slice(position, chunkSize));
            position += chunkSize;
        }

        return null;
    }

    private static bool ValidHeader(ReadOnlySpan<byte> header)
    {
        var width = BinaryPrimitives.ReadUInt32BigEndian(header[..4]);
        var height = BinaryPrimitives.ReadUInt32BigEndian(header.Slice(4, 4));
        var depth = header[8];
        var color = header[9];
        var validDepth = color switch
        {
            0 => depth is 1 or 2 or 4 or 8 or 16,
            2 or 4 or 6 => depth is 8 or 16,
            3 => depth is 1 or 2 or 4 or 8,
            _ => false
        };
        return width is > 0 and <= 4096 && height is > 0 and <= 4096 &&
            (long)width * height <= 12_000_000 && validDepth &&
            header[10] == 0 && header[11] == 0 && header[12] <= 1;
    }

    private static uint Crc(ReadOnlySpan<byte> bytes)
    {
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc = CrcTable[(byte)(crc ^ value)] ^ (crc >> 8);
        }
        return ~crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint index = 0; index < table.Length; index++)
        {
            var value = index;
            for (var bit = 0; bit < 8; bit++)
            {
                value = (value & 1) == 1 ? 0xEDB88320u ^ (value >> 1) : value >> 1;
            }
            table[index] = value;
        }
        return table;
    }
}
