namespace Visibeam.Ingestion.Recording;

public sealed record RecorderPass(Guid SiteId, Guid ViewId, DateTimeOffset ViewedAt, bool Replay, bool Heatmap);
