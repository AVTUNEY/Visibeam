using Microsoft.Extensions.Time.Testing;
using Visibeam.Ingestion.Recording;

namespace Visibeam.Ingestion.Tests.Recording;

public sealed class RecorderPassesTests
{
    private static readonly DateTimeOffset _now = new(2026, 3, 10, 10, 0, 0, TimeSpan.Zero);
    private static readonly RecorderPass _pass = new(Guid.NewGuid(), Guid.NewGuid(), _now, true, false);

    private readonly FakeTimeProvider _clock = new(_now);

    [Fact]
    public void Open_ReturnsWhatWasSealed()
    {
        var passes = new RecorderPasses([1, 2, 3], _clock);

        Assert.Equal(_pass, passes.Open(passes.Seal(_pass)));
        Assert.DoesNotContain(Convert.ToBase64String(_pass.ViewId.ToByteArray())[..8], passes.Seal(_pass), StringComparison.Ordinal);
    }

    [Fact]
    public void Open_RefusesAlteredForeignAndOldPasses()
    {
        var passes = new RecorderPasses([1, 2, 3], _clock);
        var text = passes.Seal(_pass);
        for (var index = 0; index < text.Length - 1; index++)
        {
            Assert.Null(passes.Open($"{text[..index]}{(text[index] == 'A' ? 'B' : 'A')}{text[(index + 1)..]}"));
        }

        foreach (var broken in new[] { null, "", "x", text[1..], $"{text}A", "<script>" })
        {
            Assert.Null(passes.Open(broken));
        }

        Assert.Null(new RecorderPasses([1, 2, 4], _clock).Open(text));
        _clock.Advance(TimeSpan.FromHours(12) + TimeSpan.FromSeconds(1));
        Assert.Null(passes.Open(text));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    [InlineData(100)]
    public void Sampling_TakesItsShareAndDecidesTheSameForAWholeDay(int rate)
    {
        var visitors = Enumerable.Range(0, 20_000).Select(static index => new Guid(index, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10)).ToArray();

        var chosen = visitors.Where(visitor => RecorderSampling.Includes(RecorderPart.Replay, visitor, _now, rate)).ToArray();

        Assert.InRange(chosen.Length / 20_000d * 100, rate - 1, rate + 1);
        Assert.All(chosen, visitor => Assert.True(RecorderSampling.Includes(RecorderPart.Replay, visitor, _now.AddHours(13), rate)));
    }
}
