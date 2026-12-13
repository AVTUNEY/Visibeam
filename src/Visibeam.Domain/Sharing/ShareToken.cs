using System.Security.Cryptography;
using Visibeam.Domain.Sites;

namespace Visibeam.Domain.Sharing;

public static class ShareToken
{
    public const int RandomLength = 28;

    private const string RandomCharacters = "23456789abcdefghjkmnpqrstuvwxyz";

    public static string Create() => RandomNumberGenerator.GetString(RandomCharacters, RandomLength);

    public static string? Normalize(string? input) => TrackedSlug.Normalize(input);
}
