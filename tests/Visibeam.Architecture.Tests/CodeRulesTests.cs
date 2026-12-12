namespace Visibeam.Architecture.Tests;

public sealed class CodeRulesTests
{
    private const int MethodLineLimit = 40;

    private static readonly string[] _markupExtensions =
        [".razor", ".css", ".ts", ".js", ".mjs", ".html", ".sql", ".sh", ".yml", ".yaml", ".csproj", ".props"];

    private static readonly string[] _systemClock = ["DateTime.Now", "DateTime.UtcNow", "DateTimeOffset.Now", "DateTimeOffset.UtcNow", "DateTime.Today"];

    private static readonly IReadOnlyList<SourceFile> _sources = [.. SourceFile.All()];

    [Fact]
    public void CSharpFiles_ContainNoComments() => Assert.Empty(_sources.SelectMany(static file => file.Comments()));

    [Fact]
    public void OtherSourceFiles_ContainNoComments()
    {
        var violations = RepositoryLayout.FilesWithExtension(_markupExtensions)
            .SelectMany(static file => MarkupFile.Comments(RepositoryLayout.Relative(file), File.ReadAllText(file)));

        Assert.Empty(violations);
    }

    [Fact]
    public void CSharpFiles_HoldOneTopLevelType() =>
        Assert.Empty(_sources.Where(static file => file.HasSeveralTopLevelTypes()).Select(static file => file.ToString()));

    [Fact]
    public void Methods_StayWithinTheLineLimit() =>
        Assert.Empty(_sources.SelectMany(static file => file.MethodsLongerThan(MethodLineLimit)));

    [Fact]
    public void Time_ComesFromTimeProvider() =>
        Assert.Empty(_sources.SelectMany(static file => file.MemberAccesses(_systemClock)));

    [Fact]
    public void StaticFields_AreReadOnly() =>
        Assert.Empty(_sources.SelectMany(static file => file.MutableStaticFields()));
}
