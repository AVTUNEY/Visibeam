using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Visibeam.Web.Accounts;

public sealed class KnownBrowser(IDataProtectionProvider provider)
{
    internal const string Cookie = "known-browser";

    private const string Purpose = "known-browser";

    private static readonly TimeSpan _lifetime = TimeSpan.FromDays(180);

    private readonly ITimeLimitedDataProtector _protector = provider.CreateProtector(Purpose).ToTimeLimitedDataProtector();

    public AttemptOwner? OwnerOf(HttpContext context, string? email)
    {
        var account = AttemptOwner.Account(email);
        return account is { } known && IdOf(context, known) is { } id ? AttemptOwner.Browser(id) : account;
    }

    public void Remember(HttpContext context, string? email)
    {
        if (AttemptOwner.Account(email) is not { } account)
        {
            return;
        }

        var id = IdOf(context, account) ?? Guid.NewGuid().ToString("N");
        context.Response.Cookies.Append(Cookie, _protector.Protect($"{id} {account.Name}", _lifetime), new()
        {
            HttpOnly = true,
            IsEssential = true,
            MaxAge = _lifetime,
            Path = Paths.SignIn,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
        });
    }

    private string? IdOf(HttpContext context, AttemptOwner account)
    {
        try
        {
            var parts = context.Request.Cookies[Cookie] is { Length: > 0 } value ? _protector.Unprotect(value).Split(' ', 2) : [];
            return parts is [var id, var name] && name == account.Name ? id : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
