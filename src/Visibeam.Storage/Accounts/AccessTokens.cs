using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Visibeam.Storage.Accounts;

internal static class AccessTokens
{
    private const int TokenBytes = 32;
    private const string SetupAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int SetupCodeLength = 12;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    public static string CreateSetupCode() => RandomNumberGenerator.GetString(SetupAlphabet, SetupCodeLength);

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    public static bool Matches(string token, byte[]? hash) => hash is not null && CryptographicOperations.FixedTimeEquals(Hash(token), hash);
}
