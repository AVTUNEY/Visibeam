using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Domain.Accounts;

public static class TimeCodes
{
    public const int KeyLength = 20;
    public const int Digits = 6;

    private const int StepSeconds = 30;
    private const int StepsAround = 1;
    private const int Modulus = 1_000_000;

    [SuppressMessage("Security", "CA5350", Justification = "RFC 6238 codes of authenticator apps are made with HMAC-SHA-1, which collisions of SHA-1 do not weaken.")]
    public static string Compute(ReadOnlySpan<byte> key, long step)
    {
        Span<byte> counter = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        Span<byte> digest = stackalloc byte[HMACSHA1.HashSizeInBytes];
        HMACSHA1.HashData(key, counter, digest);
        var number = BinaryPrimitives.ReadInt32BigEndian(digest[(digest[^1] & 0xF)..]) & int.MaxValue;
        return (number % Modulus).ToString($"D{Digits}", CultureInfo.InvariantCulture);
    }

    public static long StepAt(DateTimeOffset moment) => moment.ToUnixTimeSeconds() / StepSeconds;

    public static long? FindStep(ReadOnlySpan<byte> key, string code, DateTimeOffset now, long after)
    {
        var current = StepAt(now);
        var typed = Encoding.UTF8.GetBytes(code);
        long? found = null;
        for (var step = current - StepsAround; step <= current + StepsAround; step++)
        {
            if (CryptographicOperations.FixedTimeEquals(typed, Encoding.UTF8.GetBytes(Compute(key, step))) && step > after)
            {
                found = step;
            }
        }

        return found;
    }
}
