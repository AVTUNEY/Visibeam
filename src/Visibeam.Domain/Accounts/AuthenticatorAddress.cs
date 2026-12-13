namespace Visibeam.Domain.Accounts;

public static class AuthenticatorAddress
{
    private const int LongestAccount = 48;

    public static string Create(string product, string account, string key)
    {
        var name = account.Length > LongestAccount ? account[..LongestAccount] : account;
        return $"otpauth://totp/{Uri.EscapeDataString(product)}:{Uri.EscapeDataString(name)}?secret={key}&issuer={Uri.EscapeDataString(product)}";
    }
}
