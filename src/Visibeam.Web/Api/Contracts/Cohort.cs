using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Api.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Cohort(
    Guid Id,
    string Name,
    CohortAction Action,
    string Range,
    IReadOnlyList<string> Filters,
    IReadOnlyList<string> Properties,
    bool MatchAny,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static Cohort Of(Audience audience) => new(
        audience.Id,
        audience.Name,
        audience.Definition.Action ?? new(CohortActionKind.Page, ""),
        audience.Definition.Range ?? RangeSelection.Default.Code,
        audience.Definition.Fields,
        audience.Definition.Properties,
        audience.Definition.MatchAny,
        audience.CreatedAt,
        audience.UpdatedAt);
}
