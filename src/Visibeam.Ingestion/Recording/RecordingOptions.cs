namespace Visibeam.Ingestion.Recording;

public sealed class RecordingOptions
{
    public const string Section = "Recording";

    public int LargestChunkBytes { get; set; } = 1024 * 1024;

    public int LargestChunkBytesUnpacked { get; set; } = 12 * 1024 * 1024;

    public long LargestRecordingBytes { get; set; } = 25L * 1024 * 1024;

    public int MostChunks { get; set; } = 2_000;

    public long SiteBytesPerDay { get; set; } = 1024L * 1024 * 1024;
}
