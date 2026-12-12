using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Ingestion.Identity;

public static class SessionIdentity
{
    private const int GuidLength = 16;

    public static Guid DerivedSessionId(Guid sessionKey, string distinctId)
    {
        var input = new byte[GuidLength + Encoding.UTF8.GetByteCount(distinctId)];
        sessionKey.TryWriteBytes(input);
        Encoding.UTF8.GetBytes(distinctId, input.AsSpan(GuidLength));
        return new Guid(SHA256.HashData(input).AsSpan(0, GuidLength));
    }
}
