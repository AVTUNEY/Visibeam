namespace Visibeam.Ingestion.Recording;

internal sealed record RecordedContent(ContentHeader Header, RecorderPass Pass, MomentSpan Moments, ReadOnlyMemory<byte> Packed);
