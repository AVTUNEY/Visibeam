using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Recording;
using Visibeam.Ingestion.Recording;

namespace Visibeam.Ingestion.Tests.Recording;

public sealed class RecordingReaderTests
{
    private const string Moments = """[{"type":4,"data":{"a":[1,{"timestamp":1}]},"timestamp":1000},{"timestamp":3500,"type":2}]""";
    private const int Longest = 600;

    private static readonly DateTimeOffset _now = new(2026, 3, 10, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(_now);
    private readonly RecorderPasses _passes;
    private readonly RecordingReader _reader;

    public RecordingReaderTests()
    {
        _passes = new([1], _clock);
        _reader = new(_passes, new() { LargestChunkBytesUnpacked = 100_000, LargestChunkBytes = 50_000 }, _clock);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Chunk_TellsItsTimeByTheClockOfTheServer(bool isPacked)
    {
        var chunk = _reader.ReadChunk(Body(Moments, isPacked, now: 5000), Longest)!;

        Assert.Equal((_now.AddSeconds(-4), _now.AddSeconds(-1.5), 2), (chunk.StartedAt, chunk.EndedAt, chunk.Moments));
        Assert.Equal(Moments, Unpack(chunk.Content));
    }

    [Fact]
    public void Chunk_OfAClockThatLiesStaysBetweenTheViewAndNow()
    {
        var early = _reader.ReadChunk(Body(Moments, now: 9_000_000_000), Longest)!;
        var late = _reader.ReadChunk(Body(Moments, now: 0), Longest)!;

        Assert.Equal(_now.AddMinutes(-1), early.StartedAt);
        Assert.Equal((_now, _now), (late.StartedAt, late.EndedAt));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("[1]")]
    [InlineData("""[{"type":2}]""")]
    [InlineData("""[{"type":9,"timestamp":1}]""")]
    [InlineData("""[{"type":2,"timestamp":1}""")]
    [InlineData("""[{"type":2,"timestamp":1}] []""")]
    public void Chunk_ThatIsNoListOfMomentsIsRefused(string content) => Assert.Null(_reader.ReadChunk(Body(content), Longest));

    [Fact]
    public void Chunk_ThatUnpacksTooLargeIsRefused()
    {
        var bomb = Body($$"""[{"type":2,"timestamp":1,"data":"{{new string('a', 200_000)}}"}]""", isPacked: true);

        Assert.True(bomb.Length < 2_000);
        Assert.Null(_reader.ReadChunk(bomb, Longest));
        Assert.Null(_reader.ReadChunk(Encoding.UTF8.GetBytes($"{Header(true, 0, true)}\nnot packed"), Longest));
    }

    [Fact]
    public void Pass_OpensOnlyItsOwnPart()
    {
        Assert.Null(_reader.ReadChunk(Body(Moments, replay: false), Longest));
        Assert.Null(_reader.ReadPage(Body(Moments, replay: true)));
        Assert.NotNull(_reader.ReadPage(Body(Moments, replay: false)));
        Assert.Null(_reader.ReadChunk("{\"pass\":\"x\"}\n[]"u8.ToArray(), Longest));
    }

    [Fact]
    public void Interactions_KeepOnlyWhatIsPossible()
    {
        var body =
            $$"""
            {"pass":"{{Seal(false)}}","now":2000,"items":[
                {"number":0,"at":1000,"viewportWidth":390,"pageWidth":390,"pageHeight":2000,"depth":55},
                {"number":1,"at":1500,"viewportWidth":390,"pageWidth":390,"pageHeight":2000,"x":10,"y":20,"element":"a.b"},
                {"number":2,"at":1500,"viewportWidth":390,"pageWidth":390,"pageHeight":2000,"x":391,"y":20},
                {"number":3,"at":1500,"viewportWidth":390,"pageWidth":390,"pageHeight":2000,"x":-1,"y":20},
                {"number":501,"at":1500,"viewportWidth":390,"pageWidth":390,"pageHeight":2000,"x":1,"y":20},
                {"number":0,"at":1500,"viewportWidth":390,"pageWidth":390,"pageHeight":2000,"depth":101},
                {"number":4,"at":1500,"viewportWidth":390,"pageWidth":0,"pageHeight":2000,"x":1,"y":1}]}
            """;

        var read = _reader.ReadInteractions(Encoding.UTF8.GetBytes(body))!.Value.Items;

        Assert.Equal([(0, InteractionKind.Scroll), (1, InteractionKind.Click)], read.Select(static item => (item.Number, item.Kind)));
        Assert.Equal((55, "a.b", _now.AddSeconds(-0.5)), (read[0].Depth, read[1].Element, read[1].At));
    }

    private string Seal(bool replay) => _passes.Seal(new(Guid.NewGuid(), Guid.NewGuid(), _now.AddMinutes(-1), replay, !replay));

    private string Header(bool replay, double now, bool isPacked) =>
        $$"""{"pass":"{{Seal(replay)}}","number":0,"now":{{now}},"packed":{{(isPacked ? "true" : "false")}},"viewportWidth":1200,"pageWidth":1200,"pageHeight":900}""";

    private byte[] Body(string content, bool isPacked = false, double now = 5000, bool replay = true)
    {
        using var body = new MemoryStream();
        body.Write(Encoding.UTF8.GetBytes($"{Header(replay, now, isPacked)}\n"));
        if (!isPacked)
        {
            body.Write(Encoding.UTF8.GetBytes(content));
            return body.ToArray();
        }

        using (var target = new GZipStream(body, CompressionLevel.Optimal, leaveOpen: true))
        {
            target.Write(Encoding.UTF8.GetBytes(content));
        }

        return body.ToArray();
    }

    private static string Unpack(ReadOnlyMemory<byte> packed)
    {
        using var reader = new StreamReader(new GZipStream(new MemoryStream(packed.ToArray()), CompressionMode.Decompress));
        return reader.ReadToEnd();
    }
}
