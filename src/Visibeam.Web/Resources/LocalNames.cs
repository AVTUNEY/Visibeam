using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;

namespace Visibeam.Web.Resources;

public sealed record LocalNames(Dictionary<string, string> Regions, Dictionary<string, string> Languages)
{
    private const string FallbackLanguage = "en";

    private static readonly ConcurrentDictionary<string, LocalNames> _loaded = new(StringComparer.Ordinal);

    public static LocalNames Current => _loaded.GetOrAdd(
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
        static language => Load(language) ?? Load(FallbackLanguage) ?? new([], []));

    private static LocalNames? Load(string language)
    {
        using var stream = typeof(LocalNames).Assembly.GetManifestResourceStream($"names.{language}.json");
        return stream is null ? null : JsonSerializer.Deserialize<LocalNames>(stream, JsonSerializerOptions.Web);
    }
}
