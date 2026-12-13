using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Storage.Accounts;

internal static class AccessTokens
{
    private const int TokenBytes = 32;
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 12;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    public static string CreateCode() => RandomNumberGenerator.GetString(CodeAlphabet, CodeLength);

    public static byte[] HashCode(string code) => Hash(code.Trim().ToUpperInvariant());

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    public static bool Matches(string token, byte[]? hash) => hash is not null && CryptographicOperations.FixedTimeEquals(Hash(token), hash);
}
