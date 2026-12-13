namespace Visibeam.Ingestion.Recording;

public sealed record RecordedChunk(
    RecorderPass Pass, int Number, DateTimeOffset StartedAt, DateTimeOffset EndedAt, int Moments, ReadOnlyMemory<byte> Content, int LongestSeconds);
