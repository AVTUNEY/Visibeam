using Bunit;
using Visibeam.Components.Controls;

namespace Visibeam.Components.Tests;

public sealed class CopyTests : BunitContext
{
    [Fact]
    public void Button_PointsAtTheTextItCopies()
    {
        var copy = Render<VbCopy>(parameters => parameters
            .Add(item => item.Id, "address")
            .Add(item => item.Value, "<img src=\"https://go.example/p/a\">")
            .Add(item => item.Label, "Copy the address of Letter")
            .Add(item => item.CopyText, "Copy")
            .Add(item => item.CopiedText, "Copied"));

        var button = copy.Find("button[type=button]");

        Assert.Equal("<img src=\"https://go.example/p/a\">", copy.Find($"#{button.GetAttribute("data-copy")}").TextContent);
        Assert.Equal("Copy the address of Letter", button.GetAttribute("aria-label"));
        Assert.Equal("Copied", copy.Find("[role=status]").TextContent.Trim());
    }
}
