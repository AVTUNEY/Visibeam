using System.Text;
using Visibeam.Web.Features.Export;

namespace Visibeam.Web.Tests;

public sealed class CsvTextTests
{
    [Theory]
    [InlineData("=1+1", "\"'=1+1\"")]
    [InlineData("+1", "\"'+1\"")]
    [InlineData("-1", "\"'-1\"")]
    [InlineData("@SUM(A1)", "\"'@SUM(A1)\"")]
    [InlineData("\t=1", "\"'\t=1\"")]
    [InlineData("\r=1", "\"'\r=1\"")]
    [InlineData("/a;=1", "\"/a;=1\"")]
    [InlineData("say \"hi\", you", "\"say \"\"hi\"\", you\"")]
    [InlineData("a=b", "\"a=b\"")]
    [InlineData("", "\"\"")]
    public void Words_AreQuotedAndNeverFormulas(string text, string expected) => Assert.Equal(expected, CsvText.Words(text));

    [Fact]
    public void Numbers_DoNotDependOnTheLanguage()
    {
        Assert.Equal("-1200", CsvText.Number(-1200L));
        Assert.Equal("0.3333", CsvText.Number(1.0 / 3));
        Assert.Equal("", CsvText.Number((double?)null));
    }

    [Fact]
    public async Task Files_StartWithAByteOrderMark()
    {
        using var output = new MemoryStream();
        await using (var file = new CsvWriter(output))
        {
            await file.WriteAsync([CsvText.Words("გვერდი"), "1"], TestContext.Current.CancellationToken);
        }

        Assert.Equal([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("\"გვერდი\",1\r\n")], output.ToArray());
    }
}
