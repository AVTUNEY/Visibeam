using Microsoft.AspNetCore.Mvc;

namespace Visibeam.Web.Api.Reports;

internal sealed record FieldsQuery : TableQuery
{
    [FromQuery(Name = "by")]
    public string? Fields { get; init; }
}
