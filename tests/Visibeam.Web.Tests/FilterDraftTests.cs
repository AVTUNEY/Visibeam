using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Tests;

public sealed class FilterDraftTests
{
    private static readonly ReportAddress _empty = new() { Path = "/w/acme/0" };

    private readonly ValueNames _names = CreateNames();

    [Fact]
    public void SeveralValues_BecomeOneFilter()
    {
        var draft = new FilterDraft { Value = " /a " };
        draft.Keep(_names);
        draft.Value = "/a";
        draft.Keep(_names);
        draft.Value = "/b";

        var filter = Assert.Single(draft.ApplyTo(_empty, _names).Filters.Fields);

        Assert.Equal("path:is:%2Fa,%2Fb", FilterCode.Format(filter));
    }

    [Fact]
    public void NamesOnTheScreen_BecomeCodes()
    {
        var draft = new FilterDraft();
        draft.Change(FilterField.Country);
        draft.Value = "georgia";
        draft.Keep(_names);
        draft.Value = "Germany";

        Assert.Equal("country:is:GE,DE", FilterCode.Format(draft.ApplyTo(_empty, _names).Filters.Fields[0]));
    }

    [Fact]
    public void Editing_StartsWithTheFilterAndReplacesIt()
    {
        var address = _empty.With(new ReportFilter(FilterField.Country, FilterOperator.Is, ["GE"])).With(new ReportFilter(FilterField.Title, FilterOperator.Is, ["x"]));
        var draft = FilterDraft.Of(address.Filters.Fields[0], _names);
        Assert.True(draft.IsEdit);
        Assert.Equal("Georgia", draft.Value);

        draft.Operator = FilterOperator.IsNot;
        draft.Keep(_names);
        draft.Value = "Germany";

        Assert.Equal(["country:not:GE,DE", "title:is:x"], draft.ApplyTo(address, _names).Filters.Fields.Select(FilterCode.Format));
    }

    [Fact]
    public void Editing_CanTurnAFieldIntoAProperty()
    {
        var address = _empty.With(new ReportFilter(FilterField.Path, FilterOperator.Is, ["/a", "/b"]));
        var draft = FilterDraft.Of(address.Filters.Fields[0], _names);
        Assert.Equal(["/a", "/b"], draft.Chosen);

        draft.Source = FilterSource.SessionProperty;
        Assert.False(draft.IsComplete);
        draft.Property.Name("seats", [new("seats", PropertyKind.Number, 3)]);
        draft.Property.Value = "3";
        var filters = draft.ApplyTo(address, _names).Filters;

        Assert.Empty(filters.Fields);
        Assert.Equal(new(PropertyOwner.Session, "seats", PropertyKind.Number, PropertyOperator.Is, "3"), Assert.Single(filters.Properties));
    }

    [Fact]
    public void KnownNames_BringTheirKind()
    {
        var draft = new PropertyDraft { Operator = PropertyOperator.Contains };

        draft.Name("pri", [new("price", PropertyKind.Number, 9)]);
        Assert.Equal((PropertyKind.Text, PropertyOperator.Contains), (draft.Kind, draft.Operator));
        draft.Name("price", [new("price", PropertyKind.Number, 9), new("price", PropertyKind.Text, 1)]);

        Assert.Equal((PropertyKind.Number, PropertyOperator.Is), (draft.Kind, draft.Operator));
        draft.Change(PropertyKind.Text);
        draft.Name("price", [new("price", PropertyKind.Number, 9), new("price", PropertyKind.Text, 1)]);
        Assert.Equal(PropertyKind.Text, draft.Kind);
    }

    private static ValueNames CreateNames()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        var services = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
        return new(services.GetRequiredService<IStringLocalizer<Text>>());
    }
}
