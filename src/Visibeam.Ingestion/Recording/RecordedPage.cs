namespace Visibeam.Ingestion.Recording;

public sealed record RecordedPage(RecorderPass Pass, int ViewportWidth, int PageWidth, int PageHeight, ReadOnlyMemory<byte> Content);
