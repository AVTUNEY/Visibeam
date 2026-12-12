namespace Visibeam.Architecture.Tests;

public sealed class CommentDetectionTests
{
    private const string Slashes = "//";

    [Fact]
    public void CSharp_FindsLineBlockDocumentationAndRegion()
    {
        var source = $"{Slashes} a\nclass A\n{{\n    /{"*"} b */ int _x;\n    {Slashes}/ c\n    #region d\n    #endregion\n}}";

        Assert.Equal(["f.cs:1", "f.cs:4", "f.cs:5", "f.cs:6", "f.cs:7"], new SourceFile("f.cs", source).Comments());
    }

    [Fact]
    public void CSharp_IgnoresSlashesInsideStrings() =>
        Assert.Empty(new SourceFile("f.cs", $"class A {{ string _u = \"https:{Slashes}a.test {Slashes} b\"; }}").Comments());

    [Theory]
    [InlineData(".razor", "<!-- x -->", true)]
    [InlineData(".razor", "@* x *@", true)]
    [InlineData(".razor", "<a href=\"https://a.test\">a</a>", false)]
    [InlineData(".css", "a { color: red; } /* x */", true)]
    [InlineData(".ts", "const a = 1; // x", true)]
    [InlineData(".ts", "const a = 'https://a.test';", false)]
    [InlineData(".sh", "echo a # x", true)]
    [InlineData(".sh", "#!/usr/bin/env bash", false)]
    [InlineData(".sql", "select 1 -- x", true)]
    public void OtherFiles_AreScannedByTheirOwnSyntax(string extension, string line, bool expected) =>
        Assert.Equal(expected, MarkupFile.HasComment(extension, line));
}
