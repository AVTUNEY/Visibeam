using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Visibeam.Storage.Protection;

namespace Visibeam.Web.Protection;

internal sealed partial class SecretProtector(IDataProtectionProvider provider, ILogger<SecretProtector> logger) : ISecretProtector
{
    private const string Purpose = "second-factor";

    public string Protect(Guid owner, byte[] secret) => Convert.ToBase64String(For(owner).Protect(secret));

    public byte[]? Unprotect(Guid owner, string secret)
    {
        try
        {
            return For(owner).Unprotect(Convert.FromBase64String(secret));
        }
        catch (CryptographicException exception)
        {
            SecretUnreadable(exception);
            return null;
        }
    }

    private IDataProtector For(Guid owner) => provider.CreateProtector(Purpose, owner.ToString());

    [LoggerMessage(3061, LogLevel.Error, "The key of a second factor cannot be read. Was Protection:Secret changed, or the table protection_keys emptied?")]
    private partial void SecretUnreadable(Exception exception);
}
