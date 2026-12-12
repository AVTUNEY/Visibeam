namespace Visibeam.Web.Features.Audiences;

public sealed record AudiencesData(Dictionary<Guid, long?> Visitors, long? DraftVisitors);
