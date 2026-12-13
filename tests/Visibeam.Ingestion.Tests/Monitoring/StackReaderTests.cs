using Visibeam.Domain.Monitoring;
using Visibeam.Ingestion.Monitoring;

namespace Visibeam.Ingestion.Tests.Monitoring;

public sealed class StackReaderTests
{
    [Fact]
    public void Read_UnderstandsChromium() => Assert.Equal(
        [
            new("https://a.example/app.js", "Cart.total", 12, 34),
            new("https://a.example/app.js", null, 1, 2),
            new("https://a.example/app.js", "load", 5, 6),
        ],
        StackReader.Read("""
            TypeError: x is not a function
                at Cart.total (https://a.example/app.js:12:34)
                at https://a.example/app.js:1:2
                at async load (https://a.example/app.js:5:6)
            """));

    [Fact]
    public void Read_UnderstandsFirefoxAndSafari() => Assert.Equal(
        [new("https://a.example/@shop/app.js", "total", 12, 34), new("https://a.example/app.js", null, 1, 2)],
        StackReader.Read("total@https://a.example/@shop/app.js:12:34\n@https://a.example/app.js:1:2\n[native code]"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(":::")]
    [InlineData("at (:1:2)")]
    [InlineData("time is 10:20:30")]
    [InlineData("at x:99999999999:1")]
    public void Read_IgnoresWhatIsNoFrame(string? stack) => Assert.Empty(StackReader.Read(stack));

    [Fact]
    public void Read_KeepsALimitedNumberOfFrames() =>
        Assert.Equal(ErrorLengths.Frames, StackReader.Read(string.Join('\n', Enumerable.Repeat("at a (https://a.example/a.js:1:2)", 80))).Count);
}
