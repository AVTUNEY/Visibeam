using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Administration;

internal sealed class Administrators(WebDataSource database)
{
    public async Task<(DatabaseSession Session, Person Administrator)?> OpenAsync(Guid personId, CancellationToken cancellationToken)
    {
        var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        try
        {
            await session.Context.Installations.FromSql($"select * from installation for update").SingleAsync(cancellationToken);
            if (await session.Context.People.AsNoTracking().SingleOrDefaultAsync(
                item => item.Id == personId && item.Role == InstallationRole.Administrator && item.DisabledAt == null, cancellationToken) is { } person)
            {
                return (session, person);
            }
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }

        await session.DisposeAsync();
        return null;
    }

    public async Task<IReadOnlyList<WorkspaceAccess>> WorkspacesAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand("select administered_workspaces($1)");
        command.Parameters.Add(new() { Value = personId });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var found = new List<WorkspaceAccess>();
        while (await reader.ReadAsync(cancellationToken))
        {
            found.Add(new(reader.GetGuid(0), "", "", WorkspaceRole.Owner));
        }

        return found;
    }
}
