using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record Goal(Guid Id, string Name, Step Step, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static Goal Of(SavedReport report) =>
        new(report.Id, report.Name, Step.Of(report.Definition.Steps[0]), report.CreatedAt, report.UpdatedAt);
}
