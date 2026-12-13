using Bunit;
using Visibeam.Components.Controls;

namespace Visibeam.Components.Tests;

public sealed class TokenTests : BunitContext
{
    [Fact]
    public void EveryToken_CanBeRemovedByName()
    {
        var removed = "";
        var tokens = Render<VbTokens>(parameters => parameters
            .Add(item => item.Label, "Chosen values")
            .Add(item => item.Items, [new("GE", "Georgia"), new("DE", "Germany")])
            .Add(item => item.RemoveText, static name => $"Remove {name}")
            .Add(item => item.OnRemove, value => removed = value));

        tokens.Find("button[aria-label='Remove Germany']").Click();

        Assert.Equal("DE", removed);
        Assert.Equal(["Georgia", "Germany"], tokens.FindAll("li span").Select(static name => name.TextContent));
    }
}
