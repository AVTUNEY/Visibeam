using System.Buffers;
using System.Security.Cryptography;

namespace Visibeam.Domain.Sites;

public static class TrackedSlug
{
    public const int ShortestLength = 3;
    public const int LongestLength = 64;

    private const int RandomLength = 12;
    private const string RandomCharacters = "23456789abcdefghjkmnpqrstuvwxyz";

    private static readonly SearchValues<char> _allowed = SearchValues.Create("abcdefghijklmnopqrstuvwxyz0123456789-_");

    public static string Create() => RandomNumberGenerator.GetString(RandomCharacters, RandomLength);

    public static string? Normalize(string? input)
    {
        var slug = input?.Trim().ToLowerInvariant() ?? "";
        return slug.Length is >= ShortestLength and <= LongestLength && !slug.AsSpan().ContainsAnyExcept(_allowed) ? slug : null;
    }
}
