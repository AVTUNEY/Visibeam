using Microsoft.AspNetCore.Identity;

namespace Visibeam.Storage.Accounts;

internal sealed class Passwords
{
    public const int ShortestPassword = 12;
    public const int LongestPassword = 200;

    private static readonly object _subject = new();

    private readonly PasswordHasher<object> _hasher = new();
    private readonly Lazy<string> _unknownPersonHash;

    public Passwords()
    {
        _unknownPersonHash = new(() => Hash(AccessTokens.Create()));
    }

    public static bool IsAcceptable(string password) => password.Length is >= ShortestPassword and <= LongestPassword;

    public string HashOfNothing() => Hash(AccessTokens.Create());

    public string Hash(string password) => _hasher.HashPassword(_subject, password);

    public bool Verify(string? hash, string password, out bool needsRehash)
    {
        var result = _hasher.VerifyHashedPassword(_subject, hash ?? _unknownPersonHash.Value, password);
        needsRehash = result == PasswordVerificationResult.SuccessRehashNeeded;
        return hash is not null && result != PasswordVerificationResult.Failed;
    }
}
