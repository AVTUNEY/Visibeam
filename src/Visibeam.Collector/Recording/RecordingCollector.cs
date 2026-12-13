using Visibeam.Collector.Collecting;
using Visibeam.Domain.Recording;
using Visibeam.Ingestion.Payloads;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Recording;
using Visibeam.Ingestion.Sites;

namespace Visibeam.Collector.Recording;

internal sealed class RecordingCollector(RecordingReader reader, IRecordingStore store, SiteDirectory sites, CollectorMetrics metrics) : IDisposable
{
    private readonly SemaphoreSlim _places = new(Environment.ProcessorCount * 2);

    public Task<CollectResult> AppendAsync(ReadOnlyMemory<byte> body, CancellationToken cancellationToken) =>
        CollectAsync(
            body,
            static settings => settings.Replay,
            settings => reader.ReadChunk(body, settings.LongestSeconds) is { } chunk ? store.AppendAsync(chunk, cancellationToken) : null,
            cancellationToken);

    public Task<CollectResult> KeepPageAsync(ReadOnlyMemory<byte> body, CancellationToken cancellationToken) =>
        CollectAsync(
            body,
            static settings => settings.Heatmap,
            _ => reader.ReadPage(body) is { } page ? store.KeepPageAsync(page, cancellationToken) : null,
            cancellationToken);

    public Task<CollectResult> AddAsync(ReadOnlyMemory<byte> body, CancellationToken cancellationToken) =>
        CollectAsync(
            body,
            static settings => settings.Heatmap,
            _ => reader.ReadInteractions(body) is { } batch ? store.AddAsync(batch.Pass, batch.Items, cancellationToken) : null,
            cancellationToken);

    public void Dispose() => _places.Dispose();

    private async Task<CollectResult> CollectAsync(
        ReadOnlyMemory<byte> body, Func<RecorderSettings, bool> isOn, Func<RecorderSettings, Task<RecordingAnswer>?> save, CancellationToken cancellationToken)
    {
        if (reader.ReadPass(body) is not { } pass)
        {
            return Refuse(StatusCodes.Status403Forbidden, PayloadProblem.InvalidPass);
        }

        var lookup = await sites.FindAsync(pass.SiteId, cancellationToken);
        if (!lookup.IsAvailable || !await _places.WaitAsync(TimeSpan.Zero, cancellationToken))
        {
            return new(StatusCodes.Status503ServiceUnavailable, CollectResponse.Retry);
        }

        try
        {
            return lookup.Site?.Recorder is not { } settings || !isOn(settings)
                ? Refuse(StatusCodes.Status403Forbidden, PayloadProblem.RecorderOff)
                : save(settings) is { } saving ? Answer(await saving) : Refuse(StatusCodes.Status400BadRequest, PayloadProblem.InvalidRecording);
        }
        finally
        {
            _places.Release();
        }
    }

    private CollectResult Answer(RecordingAnswer answer) => answer switch
    {
        RecordingAnswer.Stored => new(StatusCodes.Status200OK, CollectResponse.Stored),
        RecordingAnswer.StoredAndWantsPage => new(StatusCodes.Status200OK, CollectResponse.Stored with { WantsPage = true }),
        RecordingAnswer.Finished => Refuse(StatusCodes.Status409Conflict, PayloadProblem.RecordingFinished),
        RecordingAnswer.UnknownView => Refuse(StatusCodes.Status404NotFound, PayloadProblem.UnknownView),
        RecordingAnswer.SiteIsFull => Refuse(StatusCodes.Status429TooManyRequests, PayloadProblem.TooMuchRecorded),
        _ => new(StatusCodes.Status503ServiceUnavailable, CollectResponse.Retry),
    };

    private CollectResult Refuse(int statusCode, PayloadProblem problem)
    {
        metrics.Rejected(problem.Code);
        return new(statusCode, new("rejected", problem.Code, problem.Message));
    }
}
