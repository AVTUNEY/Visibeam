namespace Visibeam.Architecture.Tests;

internal static class RazorCode
{
    private const string CodeDirective = "@code";
    private const string ClassHeader = "partial class RazorComponent ";

    public static SourceFile Load(string path, string text)
    {
        var start = text.IndexOf(CodeDirective, StringComparison.Ordinal);
        if (start < 0)
        {
            return new(path, "");
        }

        var linesBefore = text.AsSpan(0, start).Count('\n');
        return new(path, new string('\n', linesBefore) + ClassHeader + text[(start + CodeDirective.Length)..]);
    }
}
