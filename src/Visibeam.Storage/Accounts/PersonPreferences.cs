using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class PersonPreferences(WebDataSource database)
{
    public async Task ChangeLanguageAsync(Guid personId, string culture, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        await session.Context.People.Where(person => person.Id == personId)
            .ExecuteUpdateAsync(change => change.SetProperty(static person => person.Culture, culture), cancellationToken);
        await session.CommitAsync(cancellationToken);
    }

    public async Task RememberLanguageAsync(Guid personId, string culture, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        await session.Context.People.Where(person => person.Id == personId && person.Culture == null)
            .ExecuteUpdateAsync(change => change.SetProperty(static person => person.Culture, culture), cancellationToken);
        await session.CommitAsync(cancellationToken);
    }
}
