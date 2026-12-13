using System.Buffers.Binary;

namespace Visibeam.Domain.Branding;

internal static class PngLogo
{
    private const string ContentType = "image/png";
    private const int HeaderLength = 13;
    private const int Frame = 12;

    private static readonly byte[] _signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly uint[] _checks = Checks();

    public static LogoImage? Read(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(_signature))
        {
            return null;
        }

        var kept = new List<byte>(file.Length);
        kept.AddRange(_signature);
        (int Width, int Height)? size = null;
        var hasData = false;
        for (var rest = file[_signature.Length..]; Whole(rest) is var length && length > 0; rest = rest[length..])
        {
            var chunk = rest[..length];
            var type = chunk.Slice(4, 4);
            if (type.SequenceEqual("IHDR"u8) != size is null)
            {
                return null;
            }

            size ??= Size(chunk);
            hasData |= type.SequenceEqual("IDAT"u8);
            if (IsPicture(type))
            {
                kept.AddRange(chunk);
            }

            if (type.SequenceEqual("IEND"u8))
            {
                return hasData && size is { } found ? new([.. kept], ContentType, found.Width, found.Height) : null;
            }
        }

        return null;
    }

    private static int Whole(ReadOnlySpan<byte> rest)
    {
        if (rest.Length < Frame || BinaryPrimitives.ReadUInt32BigEndian(rest) is var length && length > rest.Length - Frame)
        {
            return 0;
        }

        return Check(rest.Slice(4, (int)length + 4)) == BinaryPrimitives.ReadUInt32BigEndian(rest[((int)length + 8)..]) ? (int)length + Frame : 0;
    }

    private static (int Width, int Height) Size(ReadOnlySpan<byte> chunk) =>
        chunk.Length == HeaderLength + Frame ? (Side(chunk[8..]), Side(chunk[12..])) : (0, 0);

    private static int Side(ReadOnlySpan<byte> bytes) => (int)Math.Min(int.MaxValue, BinaryPrimitives.ReadUInt32BigEndian(bytes));

    private static bool IsPicture(ReadOnlySpan<byte> type) =>
        type.SequenceEqual("IHDR"u8) || type.SequenceEqual("PLTE"u8) || type.SequenceEqual("tRNS"u8) || type.SequenceEqual("gAMA"u8)
        || type.SequenceEqual("sRGB"u8) || type.SequenceEqual("IDAT"u8) || type.SequenceEqual("IEND"u8);

    private static uint Check(ReadOnlySpan<byte> bytes)
    {
        var value = uint.MaxValue;
        foreach (var item in bytes)
        {
            value = _checks[(byte)(value ^ item)] ^ (value >> 8);
        }

        return ~value;
    }

    private static uint[] Checks()
    {
        var table = new uint[256];
        for (var index = 0u; index < table.Length; index++)
        {
            var value = index;
            for (var bit = 0; bit < 8; bit++)
            {
                value = (value & 1) == 0 ? value >> 1 : 0xEDB88320 ^ (value >> 1);
            }

            table[index] = value;
        }

        return table;
    }
}
