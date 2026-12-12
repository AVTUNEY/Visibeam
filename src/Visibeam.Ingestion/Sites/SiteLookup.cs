namespace Visibeam.Ingestion.Sites;

public readonly record struct SiteLookup(CollectedSite? Site, bool IsAvailable);
