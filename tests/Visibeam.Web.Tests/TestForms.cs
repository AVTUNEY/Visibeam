using System.Net;
using System.Text.RegularExpressions;

namespace Visibeam.Web.Tests;

internal static partial class TestForms
{
    public const string TokenField = "__RequestVerificationToken";

    public static async Task<(string Cookie, string Token)> OpenAsync(HttpClient visitor, string path)
    {
        using var response = await visitor.GetAsync(path, CancellationToken.None);
        var page = await response.Content.ReadAsStringAsync(CancellationToken.None);
        var cookies = response.Headers.GetValues("Set-Cookie").Select(static value => value.Split(';')[0]);
        return (string.Join("; ", cookies), WebUtility.HtmlDecode(VerificationToken().Match(page).Groups[1].Value));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex VerificationToken();
}
