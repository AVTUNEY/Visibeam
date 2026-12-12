namespace Visibeam.Architecture.Tests;

public sealed class CodeRulesTests
{
    private const int MethodLineLimit = 40;

    private static readonly string[] _markupExtensions =
        [".razor", ".css", ".ts", ".js", ".mjs", ".html", ".sql", ".sh", ".yml", ".yaml", ".csproj", ".props"];

    private static readonly string[] _systemClock = ["DateTime.Now", "DateTime.UtcNow", "DateTimeOffset.Now", "DateTimeOffset.UtcNow", "DateTime.Today"];

    private static readonly string[] _connectionTypes = ["NpgsqlConnection", "NpgsqlDataSource", "NpgsqlDataSourceBuilder", "DbConnection"];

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
        Assert.Empty(_sources.Where(static file => file.HasSeveralTopLevelTypes()).Select(static file => file.Path));

    [Fact]
    public void Methods_StayWithinTheLineLimit() =>
        Assert.Empty(_sources.SelectMany(static file => file.MethodsLongerThan(MethodLineLimit)));

    [Fact]
    public void Time_ComesFromTimeProvider() =>
        Assert.Empty(_sources.SelectMany(static file => file.MemberAccesses(_systemClock)));

    [Fact]
    public void StaticMembers_AreReadOnly() =>
        Assert.Empty(_sources.SelectMany(static file => file.MutableStaticMembers()));

    [Fact]
    public void Async_IsNeverBlockedOn() =>
        Assert.Empty(_sources.SelectMany(static file => file.BlockingCalls()));

    [Fact]
    public void Classes_AreSealed() =>
        Assert.Empty(_sources.Where(static file => !file.Path.EndsWith(".razor", StringComparison.Ordinal)).SelectMany(static file => file.UnsealedClasses()));

    [Fact]
    public void DatabaseConnections_AreOpenedOnlyInStorage() =>
        Assert.Empty(_sources
            .Where(static file => file.Path.StartsWith("src", StringComparison.Ordinal) && !file.Path.Contains("Visibeam.Storage", StringComparison.Ordinal))
            .SelectMany(static file => file.TypeUses(_connectionTypes)));
}
