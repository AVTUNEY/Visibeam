using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Behaviour;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.SavedReports;

public sealed class SavedReportService(TenantSessions sessions, TimeProvider clock)
{
    public async Task<IReadOnlyList<SavedReport>> ListAsync(WorkspaceAccess access, Guid siteId, SavedReportKind kind, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.SavedReports.AsNoTracking()
            .Where(report => report.SiteId == siteId && report.Kind == kind)
            .OrderBy(static report => report.Name).ThenBy(static report => report.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> PropertiesAsync(
        WorkspaceAccess access, IReadOnlyList<Guid> reportIds, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var reports = await session.Configuration.SavedReports.AsNoTracking().Where(report => reportIds.Contains(report.Id)).ToListAsync(cancellationToken);
        return reports.ToDictionary(
            static report => report.Id,
            static IReadOnlyList<string> (report) => [.. report.Definition.Steps.SelectMany(static step => step.ToConditions()).Select(static condition => condition.Key)]);
    }

    public async Task<SavedReportChange> SaveAsync(
        WorkspaceAccess access, Guid siteId, Guid? reportId, SavedReportKind kind, string name, SavedReportDefinition definition, CancellationToken cancellationToken)
    {
        var problem = access.CanManageSites ? SavedReportRules.Check(kind, name, definition) : SavedReportProblem.NotAllowed;
        if (problem != SavedReportProblem.None)
        {
            return new(null, problem);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (!await SiteHold.TakeAsync(session, siteId, cancellationToken))
        {
            return new(null, SavedReportProblem.NotFound);
        }

        var reports = session.Configuration.SavedReports;
        var now = clock.GetUtcNow();
        var report = reportId is { } id
            ? await reports.SingleOrDefaultAsync(item => item.Id == id && item.SiteId == siteId && item.Kind == kind, cancellationToken)
            : await reports.CountAsync(item => item.SiteId == siteId && item.Kind == kind, cancellationToken) < SavedReportRules.MostReports
                ? reports.Add(Create(access, siteId, kind, name, definition, now)).Entity
                : null;
        if (report is null)
        {
            return new(null, reportId is null ? SavedReportProblem.TooMany : SavedReportProblem.NotFound);
        }

        report.Name = name.Trim();
        report.Definition = definition;
        report.UpdatedAt = now;
        await session.CommitAsync(cancellationToken);
        return new(report, SavedReportProblem.None);
    }

    public async Task<SavedReportProblem> DeleteAsync(WorkspaceAccess access, Guid siteId, Guid reportId, CancellationToken cancellationToken)
    {
        if (!access.CanManageSites)
        {
            return SavedReportProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var deleted = await session.Configuration.SavedReports.Where(item => item.Id == reportId && item.SiteId == siteId).ExecuteDeleteAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
        return deleted == 0 ? SavedReportProblem.NotFound : SavedReportProblem.None;
    }

    private static SavedReport Create(
        WorkspaceAccess access, Guid siteId, SavedReportKind kind, string name, SavedReportDefinition definition, DateTimeOffset now) =>
        new()
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            SiteId = siteId,
            Kind = kind,
            Name = name,
            Definition = definition,
            CreatedAt = now,
        };
}
