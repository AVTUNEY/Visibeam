using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Administration;

public sealed class InstallationService(WebDataSource database, TimeProvider clock)
{
    private readonly Administrators _administrators = new(database);

    public async Task<InstallationSettings> ReadAsync(CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        return await session.Context.Installations
            .Select(static installation => new InstallationSettings(installation.PasswordSignIn, installation.WorkspaceCreation))
            .SingleAsync(cancellationToken);
    }

    public async Task<AdministrationProblem> SaveAsync(Guid actorId, InstallationSettings settings, CancellationToken cancellationToken)
    {
        if (await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var session, Administrator: var actor } || !Enum.IsDefined(settings.WorkspaceCreation))
        {
            return AdministrationProblem.NotAllowed;
        }

        await using (session)
        {
            var installation = await session.Context.Installations.SingleAsync(cancellationToken);
            var earlier = new InstallationSettings(installation.PasswordSignIn, installation.WorkspaceCreation);
            if (earlier != settings)
            {
                installation.PasswordSignIn = settings.PasswordSignIn;
                installation.WorkspaceCreation = settings.WorkspaceCreation;
                session.Record(clock.GetUtcNow(), new(actor.Id, actor.DisplayName), new(AuditAction.InstallationSettingsChanged));
                await session.CommitAsync(cancellationToken);
            }

            return AdministrationProblem.None;
        }
    }
}
