using System.Text.Json;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Text;

namespace Visibeam.Ingestion.Recording;

public sealed class RecordingReader(RecorderPasses passes, RecordingOptions options, TimeProvider clock)
{
    private const byte HeaderEnd = (byte)'\n';
    private const int LongestHeader = 1_024;
    private const int MostItems = 100;

    public RecordedChunk? ReadChunk(ReadOnlyMemory<byte> body, int longestSeconds)
    {
        if (ReadContent(body) is not { Pass.Replay: true } content || content.Header.Number < 0 || content.Header.Number >= options.MostChunks)
        {
            return null;
        }

        var startedAt = At(content.Pass, content.Header.Now, content.Moments.First);
        var endedAt = At(content.Pass, content.Header.Now, content.Moments.Last);
        return new(content.Pass, content.Header.Number, startedAt, endedAt, content.Moments.Count, content.Packed, longestSeconds);
    }

    public RecordedPage? ReadPage(ReadOnlyMemory<byte> body) =>
        ReadContent(body) is { Pass.Heatmap: true } content && content.Header is { PageWidth: > 0, PageHeight: > 0 and <= RecorderLimits.DeepestPage, ViewportWidth: > 0 } header
            ? new(content.Pass, header.ViewportWidth, Math.Min(header.PageWidth, RecorderLimits.DeepestPage), header.PageHeight, content.Packed)
            : null;

    public (RecorderPass Pass, IReadOnlyList<RecordedInteraction> Items)? ReadInteractions(ReadOnlyMemory<byte> body)
    {
        var batch = Parse(body.Span);
        if (batch?.Items is not { Length: > 0 and <= MostItems } items || passes.Open(batch.Pass) is not { Heatmap: true } pass)
        {
            return null;
        }

        var interactions = new List<RecordedInteraction>(items.Length);
        foreach (var item in items)
        {
            if (Read(item, At(pass, batch.Now, item.At)) is { } interaction)
            {
                interactions.Add(interaction);
            }
        }

        return interactions.Count == 0 ? null : (pass, interactions);
    }

    public RecorderPass? ReadPass(ReadOnlyMemory<byte> body)
    {
        var end = body.Span.IndexOf(HeaderEnd);
        return passes.Open(end < 0 ? Parse(body.Span)?.Pass : ReadHeader(body.Span[..end])?.Pass);
    }

    private RecordedContent? ReadContent(ReadOnlyMemory<byte> body)
    {
        var end = body.Span.IndexOf(HeaderEnd);
        if (end is <= 0 or > LongestHeader || ReadHeader(body.Span[..end]) is not { } header || passes.Open(header.Pass) is not { } pass)
        {
            return null;
        }

        var sent = body[(end + 1)..];
        if (sent.Length > options.LargestChunkBytes)
        {
            return null;
        }

        var content = header.Packed ? ContentPacking.Unpack(sent, options.LargestChunkBytesUnpacked) : sent.ToArray();
        return content is not null && MomentScanner.Scan(content) is { } moments
            ? new(header, pass, moments, header.Packed ? sent : ContentPacking.Pack(content))
            : null;
    }

    private static ContentHeader? ReadHeader(ReadOnlySpan<byte> text)
    {
        try
        {
            return JsonSerializer.Deserialize(text, RecordingJsonContext.Default.ContentHeader);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static InteractionBatch? Parse(ReadOnlySpan<byte> text)
    {
        try
        {
            return JsonSerializer.Deserialize(text, RecordingJsonContext.Default.InteractionBatch);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static RecordedInteraction? Read(InteractionPayload item, DateTimeOffset at)
    {
        if (item.Number is < 0 or > RecorderLimits.MostInteractionsPerView || item.ViewportWidth <= 0 || item.PageWidth <= 0 || item.PageHeight <= 0)
        {
            return null;
        }

        var (width, height) = (Math.Min(item.PageWidth, RecorderLimits.DeepestPage), Math.Min(item.PageHeight, RecorderLimits.DeepestPage));
        if (item.Number == 0)
        {
            return item.Depth is >= 0 and <= 100
                ? new(0, InteractionKind.Scroll, at, item.ViewportWidth, width, height, null, null, item.Depth, null)
                : null;
        }

        return item is { X: { } x, Y: { } y } && x >= 0 && x <= width && y >= 0 && y <= height
            ? new(item.Number, InteractionKind.Click, at, item.ViewportWidth, width, height, x, y, null, SafeText.Clean(item.Element, RecorderLimits.LongestElement))
            : null;
    }

    private DateTimeOffset At(RecorderPass pass, double clientNow, double clientMoment)
    {
        var now = clock.GetUtcNow();
        var age = clientNow - clientMoment;
        var moment = double.IsFinite(age) && age >= 0 && age < (now - pass.ViewedAt).TotalMilliseconds ? now - TimeSpan.FromMilliseconds(age) : age < 0 ? now : pass.ViewedAt;
        return moment < pass.ViewedAt ? pass.ViewedAt : moment;
    }
}
