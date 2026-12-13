using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Providers;

public sealed class ProviderSignIn(WebDataSource database, TimeProvider clock)
{
    private const int LongestIdentifier = 500;

    private readonly Passwords _passwords = new();

    public async Task<ProviderOutcome> SignInAsync(
        ProviderIdentity identity, ProviderRules rules, Guid? signedInAs, string? browser, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var (person, problem) = await FindAsync(session, identity, rules, signedInAs, now, cancellationToken);
        if (person is null || problem != ProviderProblem.None)
        {
            session.Context.ChangeTracker.Clear();
            session.Record(now, AuditActor.Unknown, new(AuditAction.SignInFailed, person?.DisplayName, null, identity.Provider));
            await session.CommitAsync(cancellationToken);
            return new(problem, SignInOutcome.Refused);
        }

        var outcome = await SignInGate.PassAsync(session, person, browser, identity.Provider, now, cancellationToken);
        await session.CommitAsync(cancellationToken);
        return new(ProviderProblem.None, outcome);
    }

    public async Task<bool> IsConnectedAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        return await session.Context.ProviderLinks.AnyAsync(link => link.PersonId == personId, cancellationToken);
    }

    private async Task<(Person? Person, ProviderProblem Problem)> FindAsync(
        DatabaseSession session, ProviderIdentity identity, ProviderRules rules, Guid? signedInAs, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (EmailAddress.Normalize(identity.Email) is not { } email || !identity.IsEmailVerified || identity.Subject.Length is 0 or > LongestIdentifier)
        {
            return (null, ProviderProblem.EmailNotVerified);
        }

        if (!rules.Domains.Contains(email[(email.IndexOf('@', StringComparison.Ordinal) + 1)..], StringComparer.OrdinalIgnoreCase))
        {
            return (null, ProviderProblem.DomainNotAllowed);
        }

        await session.Context.Installations.FromSql($"select * from installation for update").AsNoTracking().SingleAsync(cancellationToken);
        var linked = await session.Context.ProviderLinks.Where(link => link.Issuer == identity.Issuer && link.Subject == identity.Subject)
            .Join(session.Context.People, static link => link.PersonId, static person => person.Id, static (_, person) => person)
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (linked is not null)
        {
            return (linked, linked.DisabledAt is null ? ProviderProblem.None : ProviderProblem.Disabled);
        }

        var known = await session.Context.People.AsNoTracking().SingleOrDefaultAsync(person => person.Email == email, cancellationToken);
        return known is null
            ? await CreateAsync(session, identity, rules, email, now, cancellationToken)
            : await ConnectAsync(session, identity, known, signedInAs, now, cancellationToken);
    }

    private static async Task<(Person?, ProviderProblem)> ConnectAsync(
        DatabaseSession session, ProviderIdentity identity, Person person, Guid? signedInAs, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (person.DisabledAt is not null)
        {
            return (person, ProviderProblem.Disabled);
        }

        var earlier = session.Context.ProviderLinks.Where(link => link.PersonId == person.Id && link.Issuer == identity.Issuer);
        if (signedInAs != person.Id && (person.HasPassword || await earlier.AnyAsync(cancellationToken)))
        {
            return (person, ProviderProblem.SignInFirst);
        }

        await earlier.ExecuteDeleteAsync(cancellationToken);
        await LinkAsync(session, identity, person, now, cancellationToken);
        return (person, ProviderProblem.None);
    }

    private async Task<(Person?, ProviderProblem)> CreateAsync(
        DatabaseSession session, ProviderIdentity identity, ProviderRules rules, string email, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!rules.CreatesPeople || !await session.Context.Installations.AnyAsync(static installation => installation.CompletedAt != null, cancellationToken))
        {
            return (null, ProviderProblem.NoAccount);
        }

        var name = string.IsNullOrWhiteSpace(identity.Name) ? email : identity.Name.Trim();
        var person = new Person
        {
            Id = Guid.CreateVersion7(now),
            Email = email,
            DisplayName = name.Length > AccountService.LongestName ? name[..AccountService.LongestName] : name,
            PasswordHash = _passwords.HashOfNothing(),
            HasPassword = false,
            Role = rules.Role,
            CreatedAt = now,
        };
        session.Context.Add(person);
        session.Record(now, AuditActor.Unknown, new(AuditAction.PersonCreated, person.DisplayName, null, $"{rules.Role}"));
        await session.Context.SaveChangesAsync(cancellationToken);
        await LinkAsync(session, identity, person, now, cancellationToken);
        return (person, ProviderProblem.None);
    }

    private static async Task LinkAsync(DatabaseSession session, ProviderIdentity identity, Person person, DateTimeOffset now, CancellationToken cancellationToken)
    {
        session.Context.Add(new ProviderLink { Issuer = identity.Issuer, Subject = identity.Subject, PersonId = person.Id, CreatedAt = now });
        session.Record(now, new(person.Id, person.DisplayName), new(AuditAction.ProviderConnected, person.DisplayName, null, identity.Provider));
        await session.Context.SaveChangesAsync(cancellationToken);
    }
}
