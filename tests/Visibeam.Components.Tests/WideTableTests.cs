using Bunit;
using Visibeam.Components.Controls;
using Visibeam.Components.Figures;

namespace Visibeam.Components.Tests;

public sealed class WideTableTests : BunitContext
{
    [Fact]
    public void Table_IsAScrollableRegionWithACaption()
    {
        var table = Render<VbWideTable>(parameters => parameters
            .Add(item => item.Caption, "Log").Add(item => item.Head, "<th>Time</th>").Add(item => item.Body, "<tr><td>Now</td></tr>"));

        Assert.Equal(("0", "Log"), (table.Find("[role=region]").GetAttribute("tabindex"), table.Find("[role=region]").GetAttribute("aria-label")));
        Assert.Equal("Log", table.Find("caption").TextContent);
        Assert.Equal("Now", table.Find("tbody td").TextContent);
    }

    [Fact]
    public async Task Search_SendsWhatWasTyped()
    {
        var sent = "";
        var search = Render<VbSearch>(parameters => parameters
            .Add(item => item.Id, "search").Add(item => item.Label, "Search").Add(item => item.SubmitText, "Go")
            .Add(item => item.Value, "old").Add(item => item.OnSearch, value => sent = value));

        Assert.Equal("old", search.Find("input").GetAttribute("value"));
        await search.Find("input").InputAsync("new");
        await search.Find("form").SubmitAsync();

        Assert.Equal("new", sent);
    }

    [Fact]
    public void RankList_ShowsASecondNumberAndTheChosenRow()
    {
        var list = Render<VbRankList>(parameters => parameters
            .Add(item => item.Items, [new RankItem("buy", "3", "75%", 0.75, Href: "/x") { Second = "2", IsCurrent = true }])
            .Add(item => item.Header, "Events").Add(item => item.Caption, "Events").Add(item => item.ValueHeader, "Times")
            .Add(item => item.SecondHeader, "Visitors").Add(item => item.ShareHeader, "Share").Add(item => item.EmptyText, "Nothing"));

        Assert.Equal(["Events", "Times", "Visitors", "Share"], list.FindAll("thead th").Select(static header => header.TextContent));
        Assert.Equal(["3", "2", "75%"], list.FindAll("tbody td").Select(static cell => cell.TextContent));
        Assert.Equal("true", list.Find("tbody a").GetAttribute("aria-current"));
    }
}
