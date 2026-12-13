using System.Buffers.Binary;

namespace Visibeam.Domain.Branding;

internal static class JpegLogo
{
    private const string ContentType = "image/jpeg";
    private const byte Mark = 0xFF;
    private const byte End = 0xD9;
    private const byte Scan = 0xDA;
    private const byte ColourSettings = 0xEE;
    private const int ShortestFrame = 8;

    private static readonly byte[] _start = [Mark, 0xD8];

    public static LogoImage? Read(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(_start))
        {
            return null;
        }

        var kept = new List<byte>(file.Length);
        kept.AddRange(_start);
        var (width, height, position) = (0, 0, _start.Length);
        while (position + 4 <= file.Length && file[position] == Mark)
        {
            var kind = file[position + 1];
            var length = BinaryPrimitives.ReadUInt16BigEndian(file[(position + 2)..]);
            if (length < 2 || position + 2 + length > file.Length)
            {
                return null;
            }

            var segment = file.Slice(position, length + 2);
            if (IsFrame(kind) && segment.Length > ShortestFrame)
            {
                (height, width) = (BinaryPrimitives.ReadUInt16BigEndian(segment[5..]), BinaryPrimitives.ReadUInt16BigEndian(segment[7..]));
            }

            if (!IsRemark(kind))
            {
                kept.AddRange(segment);
            }

            position += segment.Length;
            if (kind == Scan)
            {
                return Finish(file[position..], kept, width, height);
            }
        }

        return null;
    }

    private static LogoImage? Finish(ReadOnlySpan<byte> rest, List<byte> kept, int width, int height)
    {
        var end = rest.LastIndexOf([Mark, End]);
        if (end < 0 || width == 0 || height == 0 || HasRemarks(rest[..end]))
        {
            return null;
        }

        kept.AddRange(rest[..(end + 2)]);
        return new([.. kept], ContentType, width, height);
    }

    private static bool HasRemarks(ReadOnlySpan<byte> scans)
    {
        for (var index = 0; index + 1 < scans.Length; index++)
        {
            if (scans[index] == Mark && (scans[index + 1] == End || IsRemark(scans[index + 1])))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsFrame(byte kind) => kind is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC);

    private static bool IsRemark(byte kind) => kind is >= 0xE0 and <= 0xEF and not ColourSettings or 0xFE;
}
