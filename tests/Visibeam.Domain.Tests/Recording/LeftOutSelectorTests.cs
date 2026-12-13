using Visibeam.Domain.Recording;

namespace Visibeam.Domain.Tests.Recording;

public sealed class LeftOutSelectorTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData(" .card ", ".card")]
    [InlineData("#total\n.card .number,\r\ninput[name=\"iban\"]", "#total, .card .number, input[name=\"iban\"]")]
    [InlineData("main > div.account-box[data-kind^=\"x\"]", "main > div.account-box[data-kind^=\"x\"]")]
    public void Read_KeepsSimpleSelectors(string? typed, string expected) => Assert.Equal(expected, LeftOutSelector.Read(typed));

    [Theory]
    [InlineData(".a[")]
    [InlineData("p:hover")]
    [InlineData("..a")]
    [InlineData("a > > b")]
    [InlineData("</style><script>")]
    [InlineData("*")]
    public void Read_RefusesEverythingElse(string typed) => Assert.Null(LeftOutSelector.Read(typed));

    [Fact]
    public void Read_RefusesLongText() => Assert.Null(LeftOutSelector.Read($".{new string('a', RecorderLimits.LongestSelector)}"));
}
