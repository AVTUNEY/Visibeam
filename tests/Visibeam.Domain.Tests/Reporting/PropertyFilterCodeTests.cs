using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Tests.Reporting;

public sealed class PropertyFilterCodeTests
{
    [Fact]
    public void Code_SurvivesEveryCharacter()
    {
        var filter = new PropertyFilter(PropertyOwner.Session, "a:b.c 1", PropertyKind.Text, PropertyOperator.DoesNotMatch, "ღ:,&=#%");

        Assert.Equal(filter, PropertyFilterCode.Parse(PropertyFilterCode.Format(filter)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("event:number:above:price:ten")]
    [InlineData("event:number:contains:price:1")]
    [InlineData("event:date:before:due:2026-02-30")]
    [InlineData("event:boolean:is:gift:maybe")]
    [InlineData("0:1:0:a:b")]
    [InlineData("event:text:is::x")]
    public void Parse_RefusesWhatMakesNoSense(string? code) => Assert.Null(PropertyFilterCode.Parse(code));

    [Fact]
    public void EveryKind_HasOperators() =>
        Assert.All(Enum.GetValues<PropertyKind>(), static kind => Assert.NotEmpty(PropertyFilter.OperatorsFor(kind)));
}
