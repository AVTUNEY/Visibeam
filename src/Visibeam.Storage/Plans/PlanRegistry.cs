using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Plans;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Plans;

public sealed class PlanRegistry(WebDataSource database, PlanCatalogue catalogue)
{
    private const string Lock = "select pg_advisory_xact_lock(hashtext('plans'))";

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        await session.Context.Database.ExecuteSqlRawAsync(Lock, cancellationToken);
        var known = await session.Context.Plans.AsNoTracking().Select(static plan => plan.Code).ToListAsync(cancellationToken);
        await session.Context.Database.ExecuteSqlRawAsync("update plans set is_offered = false, is_standard = false", cancellationToken);
        for (var position = 0; position < catalogue.Offered.Count; position++)
        {
            var row = Row(catalogue.Offered[position], position);
            session.Context.Entry(row).State = known.Contains(row.Code) ? EntityState.Modified : EntityState.Added;
        }

        await session.CommitAsync(cancellationToken);
    }

    private StoredPlan Row(Plan plan, int position) => new()
    {
        Code = plan.Code,
        Position = position,
        IsOffered = true,
        IsStandard = plan.Code == catalogue.Standard.Code,
        MonthlyEvents = plan.MonthlyEvents,
        GraceEvents = plan.GraceEvents,
        Sites = plan.Sites,
        Members = plan.Members,
        KeptDays = plan.KeptDays,
        Features = [.. plan.Features.Select(static feature => $"{feature}")],
        PastDueRule = plan.PastDueRule,
        PastDueDays = plan.PastDueDays,
    };
}
