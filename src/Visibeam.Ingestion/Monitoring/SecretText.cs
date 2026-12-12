using System.Text.RegularExpressions;
using Visibeam.Domain.Text;

namespace Visibeam.Ingestion.Monitoring;

internal static partial class SecretText
{
    private const string Hidden = "[hidden]";
    private const string Email = "[email]";
    private const string Token = "[token]";
    private const string Number = "[number]";
    private const int TimeLimit = 250;

    public static string? Clean(string? value, int limit)
    {
        var text = SafeText.Clean(value, limit);
        if (text is null)
        {
            return null;
        }

        var whole = text.Length < value!.Length ? WithoutBrokenWord(text) : text;
        try
        {
            return SafeText.Clean(Scrub(whole), limit);
        }
        catch (RegexMatchTimeoutException)
        {
            return Hidden;
        }
    }

    public static bool IsSecretName(string name) => SecretName().IsMatch(name);

    private static string Scrub(string text)
    {
        text = QueryValue().Replace(text, static match => $"{match.Groups[1].Value}{Hidden}{match.Groups[2].Value}");
        text = Login().Replace(text, $"://{Hidden}@");
        text = Scheme().Replace(text, $"$1 {Hidden}");
        text = NamedValue().Replace(text, $"$1{Hidden}");
        text = EmailAddress().Replace(text, Email);
        text = SignedToken().Replace(text, Token);
        text = KnownKey().Replace(text, Token);
        text = LongKey().Replace(text, Token);
        return CardNumber().Replace(text, Number);
    }

    private static string WithoutBrokenWord(string text)
    {
        var end = text.Length;
        while (end > 0 && !char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return end == 0 ? Hidden : text[..end];
    }

    [GeneratedRegex("""([?&#;][^\s=&?#;"'<>()]{1,100}=)(?!\[hidden\])[^\s&"'<>()]*?((?::\d{1,9}){0,2})(?=[\s&"'<>()]|$)""", RegexOptions.None, TimeLimit)]
    private static partial Regex QueryValue();

    [GeneratedRegex("""://[^\s/@"'<>]{1,200}@""", RegexOptions.None, TimeLimit)]
    private static partial Regex Login();

    [GeneratedRegex("""\b(bearer|basic)\s{1,3}(?!\[hidden\])[\w.~+/=-]{6,}""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeLimit)]
    private static partial Regex Scheme();

    [GeneratedRegex(
        """((?:password|passwd|pwd|passphrase|secret|token|authorization|api[_-]?key|access[_-]?key|private[_-]?key|session[_-]?id|cookie|credentials?)["']?\s{0,3}[:=]\s{0,3})(?!\[hidden\]|bearer|basic)(?:"[^"]{0,2000}"|'[^']{0,2000}'|[^\s,;&)}\]"']+)""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeLimit)]
    private static partial Regex NamedValue();

    [GeneratedRegex("""[\w.+%-]{1,64}@[\w-]{1,63}(?:\.[\w-]{1,63}){1,5}""", RegexOptions.None, TimeLimit)]
    private static partial Regex EmailAddress();

    [GeneratedRegex("""\beyJ[\w-]{5,}\.[\w-]{5,}(?:\.[\w-]*)?""", RegexOptions.None, TimeLimit)]
    private static partial Regex SignedToken();

    [GeneratedRegex("""\b(?:sk|pk|rk|gh[opsu]|github_pat|xox[abprs]|glpat|AKIA|ASIA|AIza|ya29)[\w.-]{12,}""", RegexOptions.None, TimeLimit)]
    private static partial Regex KnownKey();

    [GeneratedRegex("""\b(?=[A-Za-z_-]{0,64}\d)[A-Za-z0-9_-]{32,}""", RegexOptions.None, TimeLimit)]
    private static partial Regex LongKey();

    [GeneratedRegex("""\b\d(?:[ -]?\d){13,18}\b""", RegexOptions.None, TimeLimit)]
    private static partial Regex CardNumber();

    [GeneratedRegex("password|passwd|pwd|passphrase|secret|token|auth|cookie|session|email|phone|card|iban|credential|api.?key", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeLimit)]
    private static partial Regex SecretName();
}
