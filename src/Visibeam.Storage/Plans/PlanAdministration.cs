using Visibeam.Domain.Plans;
using Visibeam.Storage.Administration;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Plans;

public sealed class PlanAdministration(WebDataSource database, TenantSessions sessions, TimeProvider clock)
{
    private readonly Administrators _administrators = new(database);

    public async Task<IReadOnlyDictionary<Guid, PlanStanding>> ListAsync(Guid actorId, CancellationToken cancellationToken)
    {
        var found = new Dictionary<Guid, PlanStanding>();
        foreach (var access in await _administrators.WorkspacesAsync(actorId, cancellationToken))
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            found[access.WorkspaceId] = await PlanLimits.ReadAsync(session, cancellationToken);
        }

        return found;
    }

    public async Task<AdministrationProblem> AssignAsync(Guid actorId, Guid workspaceId, Plan plan, CancellationToken cancellationToken)
    {
        if ((await _administrators.WorkspacesAsync(actorId, cancellationToken)).FirstOrDefault(item => item.WorkspaceId == workspaceId) is not { } access
            || await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var installation, Administrator: var actor })
        {
            return AdministrationProblem.NotAllowed;
        }

        await using (installation)
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            var now = clock.GetUtcNow();
            if (await PlanService.ApplyAsync(session, plan.Code, now, cancellationToken) is { } fact)
            {
                session.Record(now, new(actor.Id, actor.DisplayName), fact);
                await session.CommitAsync(cancellationToken);
            }
        }

        return AdministrationProblem.None;
    }
}
