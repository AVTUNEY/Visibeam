using System.Buffers.Binary;

namespace Visibeam.Domain.Branding;

internal static class WebpLogo
{
    private const string ContentType = "image/webp";
    private const int HeaderLength = 12;
    private const int Frame = 8;
    private const int ExtendedLength = 18;
    private const byte LosslessMark = 0x2F;
    private const int SideMask = 0x3FFF;
    private const byte AlphaFlag = 0x10;

    public static LogoImage? Read(ReadOnlySpan<byte> file)
    {
        if (file.Length < HeaderLength + Frame || !file.StartsWith("RIFF"u8) || !file[8..].StartsWith("WEBP"u8))
        {
            return null;
        }

        var kept = new List<byte>(file.Length);
        kept.AddRange(file[..HeaderLength]);
        for (var rest = file[HeaderLength..]; Whole(rest) is var length && length > 0; rest = rest[length..])
        {
            var chunk = rest[..length];
            var isLossless = chunk.StartsWith("VP8L"u8);
            if (chunk.StartsWith("VP8X"u8) && length == ExtendedLength)
            {
                kept.AddRange(chunk);
                kept[^(ExtendedLength - Frame)] &= AlphaFlag;
            }
            else if (chunk.StartsWith("ALPH"u8))
            {
                kept.AddRange(chunk);
            }
            else if (isLossless || chunk.StartsWith("VP8 "u8))
            {
                kept.AddRange(chunk);
                return (isLossless ? Lossless(chunk[Frame..]) : Lossy(chunk[Frame..])) is { } size
                    ? new(Sized(kept), ContentType, size.Width, size.Height)
                    : null;
            }
        }

        return null;
    }

    private static int Whole(ReadOnlySpan<byte> rest)
    {
        if (rest.Length < Frame || BinaryPrimitives.ReadUInt32LittleEndian(rest[4..]) is var length && length > rest.Length - Frame)
        {
            return 0;
        }

        return Math.Min(rest.Length, Frame + (int)length + (int)(length % 2));
    }

    private static byte[] Sized(List<byte> kept)
    {
        if (kept.Count % 2 != 0)
        {
            kept.Add(0);
        }

        byte[] file = [.. kept];
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), (uint)(file.Length - Frame));
        return file;
    }

    private static (int Width, int Height)? Lossy(ReadOnlySpan<byte> body) =>
        body.Length >= 10 && body[3] == 0x9D && body[4] == 0x01 && body[5] == 0x2A
            ? (BinaryPrimitives.ReadUInt16LittleEndian(body[6..]) & SideMask, BinaryPrimitives.ReadUInt16LittleEndian(body[8..]) & SideMask)
            : null;

    private static (int Width, int Height)? Lossless(ReadOnlySpan<byte> body)
    {
        if (body.Length < 5 || body[0] != LosslessMark)
        {
            return null;
        }

        var bits = BinaryPrimitives.ReadUInt32LittleEndian(body[1..]);
        return ((int)(bits & SideMask) + 1, (int)((bits >> 14) & SideMask) + 1);
    }
}
