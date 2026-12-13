using System.Buffers.Text;
using System.Security.Cryptography;

namespace Visibeam.Storage.Signals;

public static class SubscriptionTokens
{
    private const int IdBytes = 16;
    private const int ContentBytes = 1 + (3 * IdBytes);

    public static string Create(Subscription subscription, byte[] key)
    {
        var token = new byte[ContentBytes + HMACSHA256.HashSizeInBytes];
        token[0] = (byte)subscription.Kind;
        subscription.WorkspaceId.TryWriteBytes(token.AsSpan(1));
        subscription.ItemId.TryWriteBytes(token.AsSpan(1 + IdBytes));
        subscription.PersonId.TryWriteBytes(token.AsSpan(1 + (2 * IdBytes)));
        HMACSHA256.HashData(key, token.AsSpan(0, ContentBytes), token.AsSpan(ContentBytes));
        return Base64Url.EncodeToString(token);
    }

    public static Subscription? Read(string text, byte[] key)
    {
        var token = new byte[ContentBytes + HMACSHA256.HashSizeInBytes];
        if (text.Length != Base64Url.GetEncodedLength(token.Length) || !Base64Url.IsValid(text) || Base64Url.DecodeFromChars(text, token) != token.Length)
        {
            return null;
        }

        var content = token.AsSpan(0, ContentBytes);
        return CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, content), token.AsSpan(ContentBytes)) && Enum.IsDefined((SubscriptionKind)token[0])
            ? new((SubscriptionKind)token[0], Id(content, 0), Id(content, 1), Id(content, 2))
            : null;
    }

    private static Guid Id(ReadOnlySpan<byte> content, int position) => new(content.Slice(1 + (position * IdBytes), IdBytes));
}
