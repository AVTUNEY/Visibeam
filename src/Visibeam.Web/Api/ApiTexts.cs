using System.Globalization;
using System.Reflection;
using System.Text;

namespace Visibeam.Web.Api;

internal static class ApiTexts
{
    private const string Resource = "api-texts.txt";
    private const char Separator = '|';
    private const int Parts = 3;

    private static readonly Dictionary<string, (string Text, string? Example)> _texts = Load();

    public static IReadOnlyCollection<string> Keys => _texts.Keys;

    public static string Of(string key) => Find(key) ?? throw new KeyNotFoundException($"{Resource} has no text for {key}.");

    public static string With(string key, params object[] values) => string.Format(CultureInfo.InvariantCulture, CompositeFormat.Parse(Of(key)), values);

    public static string? Find(string key) => _texts.TryGetValue(key, out var text) ? text.Text : null;

    public static string? Example(string key) => _texts.TryGetValue(key, out var text) ? text.Example : null;

    private static Dictionary<string, (string Text, string? Example)> Load()
    {
        using var reader = new StreamReader(typeof(ApiTexts).Assembly.GetManifestResourceStream(Resource)!);
        var texts = new Dictionary<string, (string, string?)>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            if (line.Split(Separator, Parts) is [var key, var text, .. var rest])
            {
                texts.Add(key, (text, rest is [{ Length: > 0 } example] ? example : null));
            }
        }

        return texts;
    }
}
