namespace Visibeam.Ingestion.Recording;

public interface IRecordingStore
{
    Task<RecordingAnswer> AppendAsync(RecordedChunk chunk, CancellationToken cancellationToken);

    Task<RecordingAnswer> AddAsync(RecorderPass pass, IReadOnlyList<RecordedInteraction> interactions, CancellationToken cancellationToken);

    Task<RecordingAnswer> KeepPageAsync(RecordedPage page, CancellationToken cancellationToken);
}
