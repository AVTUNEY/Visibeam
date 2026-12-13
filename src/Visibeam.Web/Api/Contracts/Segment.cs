using Visibeam.Storage.Configuration;
using Visibeam.Web.Api.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Segment(
    Guid Id, string Name, IReadOnlyList<string> Filters, IReadOnlyList<string> Properties, bool MatchAny, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static Segment Of(Audience audience) => new(
        audience.Id,
        audience.Name,
        audience.Definition.Fields,
        audience.Definition.Properties,
        audience.Definition.MatchAny,
        audience.CreatedAt,
        audience.UpdatedAt);
}
