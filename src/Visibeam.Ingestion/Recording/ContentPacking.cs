using System.IO.Compression;

namespace Visibeam.Ingestion.Recording;

internal static class ContentPacking
{
    private const int StepLength = 64 * 1024;

    public static byte[]? Unpack(ReadOnlyMemory<byte> packed, int limit)
    {
        using var source = new GZipStream(new MemoryStream(packed.ToArray(), writable: false), CompressionMode.Decompress);
        using var unpacked = new MemoryStream(StepLength);
        var step = new byte[StepLength];
        try
        {
            for (var read = source.Read(step); read > 0; read = source.Read(step))
            {
                if (unpacked.Length + read > limit)
                {
                    return null;
                }

                unpacked.Write(step, 0, read);
            }
        }
        catch (InvalidDataException)
        {
            return null;
        }

        return unpacked.ToArray();
    }

    public static byte[] Pack(ReadOnlySpan<byte> content)
    {
        using var packed = new MemoryStream();
        using (var target = new GZipStream(packed, CompressionLevel.Optimal, leaveOpen: true))
        {
            target.Write(content);
        }

        return packed.ToArray();
    }
}
