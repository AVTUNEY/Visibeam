using System.Text.RegularExpressions;

namespace Visibeam.Architecture.Tests;

internal static partial class MarkupFile
{
    public static IEnumerable<string> Comments(string path, string text) =>
        text.Split('\n')
            .Select(static (line, index) => (line, number: index + 1))
            .Where(item => HasComment(Path.GetExtension(path), item.line))
            .Select(item => $"{path}:{item.number}");

    public static bool HasComment(string extension, string line) => extension switch
    {
        ".css" => line.Contains("/*", StringComparison.Ordinal),
        ".razor" or ".html" => MarkupComment().IsMatch(line) || LineComment().IsMatch(WithoutLiterals(line)),
        ".sql" => WithoutLiterals(line).Contains("--", StringComparison.Ordinal) || line.Contains("/*", StringComparison.Ordinal),
        ".sh" or ".yml" or ".yaml" => ShellComment().IsMatch(WithoutLiterals(line)),
        ".csproj" or ".props" or ".targets" or ".slnx" => line.Contains("<!--", StringComparison.Ordinal),
        _ => LineComment().IsMatch(WithoutLiterals(line)),
    };

    private static string WithoutLiterals(string line) => Literal().Replace(line, "''");

    [GeneratedRegex("""@\*|<!--""")]
    private static partial Regex MarkupComment();

    [GeneratedRegex("""(?<![:\\])//|/\*""")]
    private static partial Regex LineComment();

    [GeneratedRegex("""(^|\s)#(?!!)""")]
    private static partial Regex ShellComment();

    [GeneratedRegex(""""'(?:[^'\\]|\\.)*'|"(?:[^"\\]|\\.)*"|`(?:[^`\\]|\\.)*`"""")]
    private static partial Regex Literal();
}
