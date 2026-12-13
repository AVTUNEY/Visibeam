using System.Text.RegularExpressions;

namespace Visibeam.Domain.Recording;

public static partial class LeftOutSelector
{
    private const string Simple = """(?:[.#]-?[a-z_][a-z0-9_-]*|\[[a-z_][a-z0-9_-]*(?:[*^$~|]?="[^"\\\]]*")?\])""";
    private const string Element = $"(?:[a-z][a-z0-9-]*{Simple}*|{Simple}+)";
    private const int MatchMilliseconds = 200;

    public static string? Read(string? typed)
    {
        var parts = (typed ?? "").Split([',', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var joined = string.Join(", ", parts);
        return joined.Length <= RecorderLimits.LongestSelector && parts.All(static part => Selector().IsMatch(part)) ? joined : null;
    }

    [GeneratedRegex($@"^{Element}(?:(?: *> *| +){Element})*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchMilliseconds)]
    private static partial Regex Selector();
}
