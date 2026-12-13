namespace Visibeam.Domain.Accounts;

public static class EmailAddress
{
    private const int Longest = 254;

    public static string? Normalize(string? value)
    {
        var text = value?.Trim().ToLowerInvariant() ?? "";
        var at = text.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at == text.LastIndexOf('@') && at < text.Length - 1 && text.Length <= Longest
            && !text.Any(static character => char.IsWhiteSpace(character) || char.IsControl(character))
            ? text
            : null;
    }
}
