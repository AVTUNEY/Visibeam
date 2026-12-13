using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Visibeam.Ingestion.Recording;

public static class RecorderSampling
{
    private const int GuidLength = 16;
    private const uint Shares = 100;

    public static bool Includes(RecorderPart part, Guid sessionKey, DateTimeOffset moment, int rate)
    {
        Span<byte> input = stackalloc byte[GuidLength + sizeof(int) + 1];
        sessionKey.TryWriteBytes(input);
        BinaryPrimitives.WriteInt32LittleEndian(input[GuidLength..], DateOnly.FromDateTime(moment.UtcDateTime).DayNumber);
        input[^1] = (byte)part;
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(input, hash);
        return BinaryPrimitives.ReadUInt32LittleEndian(hash) % Shares < rate;
    }
}
