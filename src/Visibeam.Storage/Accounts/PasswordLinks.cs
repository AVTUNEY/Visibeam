using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class PasswordLinks(WebDataSource database, TimeProvider clock)
{
    public static readonly TimeSpan RecoveryLifetime = TimeSpan.FromHours(1);
    public static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private const int MostOpenLinks = 3;

    private readonly Passwords _passwords = new();

    public async Task<RecoveryLink?> RecoverAsync(string email, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var normalized = EmailAddress.Normalize(email);
        var now = clock.GetUtcNow();
        var person = await session.Context.People.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Email == normalized && item.DisabledAt == null, cancellationToken);
        if (person is null || await session.Context.PasswordLinks.CountAsync(link => link.PersonId == person.Id && link.ExpiresAt > now, cancellationToken) >= MostOpenLinks)
        {
            return null;
        }

        var token = Add(session, person.Id, now, RecoveryLifetime);
        session.Record(now, AuditActor.Unknown, new(AuditAction.PasswordRecoveryRequested, person.DisplayName));
        await session.CommitAsync(cancellationToken);
        return new(token, person.Email, person.DisplayName, person.Culture);
    }

    public async Task<bool> IsValidAsync(string token, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        return await FindAsync(session, token, cancellationToken) is not null;
    }

    public async Task<PasswordLinkProblem> UseAsync(string token, string password, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindAsync(session, token, cancellationToken) is not { } person)
        {
            return PasswordLinkProblem.NotValid;
        }

        if (!Passwords.IsAcceptable(password))
        {
            return PasswordLinkProblem.PasswordTooShort;
        }

        if (await session.Context.PasswordLinks.Where(link => link.TokenHash == AccessTokens.Hash(token)).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return PasswordLinkProblem.NotValid;
        }

        person.PasswordHash = _passwords.Hash(password);
        await session.Context.PasswordLinks.Where(link => link.PersonId == person.Id).ExecuteDeleteAsync(cancellationToken);
        await session.Context.SignInSessions.Where(item => item.PersonId == person.Id).ExecuteDeleteAsync(cancellationToken);
        session.Record(clock.GetUtcNow(), new(person.Id, person.DisplayName), new(AuditAction.PasswordChanged));
        await session.CommitAsync(cancellationToken);
        return PasswordLinkProblem.None;
    }

    internal static string Add(DatabaseSession session, Guid personId, DateTimeOffset now, TimeSpan lifetime)
    {
        var token = AccessTokens.Create();
        session.Context.Add(new PasswordLink
        {
            Id = Guid.CreateVersion7(now),
            PersonId = personId,
            TokenHash = AccessTokens.Hash(token),
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        });
        return token;
    }

    private async Task<Person?> FindAsync(DatabaseSession session, string token, CancellationToken cancellationToken)
    {
        var hash = AccessTokens.Hash(token);
        var now = clock.GetUtcNow();
        return await session.Context.PasswordLinks.Where(link => link.TokenHash == hash && link.ExpiresAt > now)
            .Join(session.Context.People, static link => link.PersonId, static person => person.Id, static (_, person) => person)
            .SingleOrDefaultAsync(static person => person.DisabledAt == null, cancellationToken);
    }
}
