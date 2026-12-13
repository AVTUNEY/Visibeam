using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Visibeam.Web.Features.Shares;

public sealed class ShareProofs(IDataProtectionProvider provider)
{
    private const string Purpose = "share-password";

    public string Seal(string token, string proof) => For(token).Protect(proof);

    public string? Open(string token, string? value)
    {
        try
        {
            return string.IsNullOrEmpty(value) ? null : For(token).Unprotect(value);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IDataProtector For(string token) => provider.CreateProtector(Purpose, token);
}
