using System.Buffers.Binary;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Ingestion.Identity;

public sealed class SessionKeyFactory(byte[] secret, SaltRotation rotation, bool allowClientSalt)
{
    private const int GuidLength = 16;
    private const int AddressLength = 16;
    private const byte Separator = 0;

    public Guid Create(Guid siteId, IPAddress address, string userAgent, string? clientSalt, DateTimeOffset occurredAt)
    {
        var salt = allowClientSalt ? clientSalt ?? "" : "";
        var length = GuidLength + AddressLength + sizeof(int) + Encoding.UTF8.GetMaxByteCount(userAgent.Length + salt.Length) + 1;
        var buffer = length <= 1024 ? stackalloc byte[1024] : new byte[length];
        siteId.TryWriteBytes(buffer);
        var written = GuidLength;
        address.MapToIPv6().TryWriteBytes(buffer[written..], out var addressBytes);
        written += addressBytes;
        BinaryPrimitives.WriteInt32LittleEndian(buffer[written..], SaltPeriod.Number(rotation, occurredAt));
        written += sizeof(int);
        written += Encoding.UTF8.GetBytes(userAgent, buffer[written..]);
        buffer[written++] = Separator;
        written += Encoding.UTF8.GetBytes(salt, buffer[written..]);
        return Hash(buffer[..written]);
    }

    private Guid Hash(ReadOnlySpan<byte> input)
    {
        Span<byte> hash = stackalloc byte[HMACSHA256.HashSizeInBytes];
        HMACSHA256.HashData(secret, input, hash);
        return new Guid(hash[..GuidLength]);
    }
}
