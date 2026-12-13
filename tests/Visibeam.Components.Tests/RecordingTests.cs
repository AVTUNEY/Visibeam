using System.Text.Json;
using Bunit;
using Visibeam.Components.Recording;

namespace Visibeam.Components.Tests;

public sealed class RecordingTests : BunitContext
{
    private static readonly ReplayWords _words = new()
    {
        Frame = "Frame",
        Play = "Play",
        Pause = "Pause",
        Position = "Position",
        Speed = "Speed",
        SkipIdle = "Skip",
        Happenings = "Happenings",
        Click = "Clicked",
        Input = "Typed",
        Loading = "Loading",
        Ready = "Ready",
        Failed = "Failed",
    };

    public RecordingTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Fact]
    public void Replay_HasNamedControlsThatWaitForTheRecording()
    {
        var player = Render<VbReplay>(static parameters => parameters
            .Add(static item => item.StageHref, "/stage")
            .Add(static item => item.Source, "/content")
            .Add(static item => item.Happenings, [new(5, "view", "<b>Opened</b>")])
            .Add(static item => item.Words, _words));

        Assert.Equal("Play", player.Find("[data-play]").GetAttribute("aria-label"));
        Assert.Equal("Position", player.Find("[data-line]").GetAttribute("aria-label"));
        Assert.All(player.FindAll("button, input, select"), static control => Assert.True(control.HasAttribute("disabled")));
        Assert.Equal("Loading", player.Find("[role=status]").TextContent);
        Assert.Empty(player.FindAll("b"));
    }

    [Fact]
    public void Frames_AreSandboxedNamedAndWithoutAnAddressOfTheirOwn()
    {
        var player = Render<VbReplay>(static parameters => parameters
            .Add(static item => item.StageHref, "/stage")
            .Add(static item => item.Source, "/content")
            .Add(static item => item.Happenings, [])
            .Add(static item => item.Words, _words));
        var page = Render<VbPageHeat>(static parameters => parameters
            .Add(static item => item.StageHref, "/stage")
            .Add(static item => item.Model, new("/content", 1, 1, 1, 1, [], []))
            .Add(static item => item.Title, "Frame")
            .Add(static item => item.LoadingText, "Loading")
            .Add(static item => item.ReadyText, "Ready")
            .Add(static item => item.FailedText, "Failed")
            .Add(static item => item.LowText, "Fewer")
            .Add(static item => item.HighText, "More"));

        foreach (var frame in new[] { player.Find("iframe"), page.Find("iframe") })
        {
            Assert.Equal("allow-scripts allow-same-origin", frame.GetAttribute("sandbox"));
            Assert.Equal("Frame", frame.GetAttribute("title"));
            Assert.False(frame.HasAttribute("src"));
        }
    }

    [Fact]
    public void PageHeat_HandsItsNumbersToTheScript()
    {
        var model = new PageHeatModel("/content", 1200, 3000, 100, 1000, [new(1, 2, 3)], [new(10, 0.5, "50%")]);

        var script = JsonSerializer.Serialize(model.ToScript("Ready", "Failed"), JsonSerializerOptions.Web);

        Assert.Equal(
            """{"source":"/content","view":{"width":1200,"height":3000,"columns":100,"rows":1000,"spots":[{"column":1,"row":2,"clicks":3}],"bands":[{"depth":10,"share":0.5,"text":"50%"}]},"words":{"ready":"Ready","failed":"Failed"}}""",
            script);
    }
}
