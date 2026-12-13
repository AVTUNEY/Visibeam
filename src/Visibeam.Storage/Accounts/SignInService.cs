using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class SignInService(WebDataSource database, TimeProvider clock)
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    private static readonly TimeSpan _touchInterval = TimeSpan.FromMinutes(10);

    private readonly Passwords _passwords = new();

    public Task<string?> SignInAsync(string email, string password, CancellationToken cancellationToken) =>
        SignInAsync(email, password, null, cancellationToken);

    public async Task<string?> SignInAsync(string email, string password, string? browser, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var normalized = email.Trim().ToLowerInvariant();
        var person = await session.Context.People.SingleOrDefaultAsync(item => item.Email == normalized, cancellationToken);
        var isRight = _passwords.Verify(person?.PasswordHash, password, out var needsRehash);
        if (person is null || !isRight || !await MaySignInAsync(session, person, cancellationToken))
        {
            session.Record(clock.GetUtcNow(), AuditActor.Unknown, new(AuditAction.SignInFailed, person?.DisplayName));
            await session.CommitAsync(cancellationToken);
            return null;
        }

        if (needsRehash)
        {
            person.PasswordHash = _passwords.Hash(password);
        }

        var token = Start(session, person, browser);
        await session.CommitAsync(cancellationToken);
        return token;
    }

    public async Task<PersonIdentity?> FindPersonAsync(string token, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var hash = AccessTokens.Hash(token);
        var now = clock.GetUtcNow();
        var signIn = await session.Context.SignInSessions.SingleOrDefaultAsync(
            item => item.TokenHash == hash && item.ExpiresAt > now, cancellationToken);
        if (signIn is null)
        {
            return null;
        }

        var person = await session.Context.People.AsNoTracking().SingleAsync(item => item.Id == signIn.PersonId, cancellationToken);
        if (person.DisabledAt is not null)
        {
            return null;
        }

        if (now - signIn.LastSeenAt > _touchInterval)
        {
            signIn.LastSeenAt = now;
            signIn.ExpiresAt = now + SessionLifetime;
            await session.CommitAsync(cancellationToken);
        }

        return new(
            person.Id, signIn.Id, person.Email, person.DisplayName, person.Theme, person.Culture, person.TimeZone, person.Role, (DayOfWeek?)person.FirstDayOfWeek, person.StandardRange);
    }

    public async Task<bool> IsActiveAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var now = clock.GetUtcNow();
        return await session.Context.SignInSessions.AnyAsync(
            item => item.Id == sessionId && item.ExpiresAt > now && session.Context.People.Any(person => person.Id == item.PersonId && person.DisabledAt == null),
            cancellationToken);
    }

    public async Task SignOutAsync(string token, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var hash = AccessTokens.Hash(token);
        await session.Context.SignInSessions.Where(item => item.TokenHash == hash).ExecuteDeleteAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
    }

    private string Start(DatabaseSession session, Person person, string? browser)
    {
        var now = clock.GetUtcNow();
        var token = AccessTokens.Create();
        session.Context.Add(new SignInSession
        {
            Id = Guid.CreateVersion7(now),
            PersonId = person.Id,
            TokenHash = AccessTokens.Hash(token),
            Browser = browser,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now + SessionLifetime,
        });
        session.Record(now, new(person.Id, person.DisplayName), new(AuditAction.SignedIn));
        return token;
    }

    private static async Task<bool> MaySignInAsync(DatabaseSession session, Person person, CancellationToken cancellationToken) =>
        person.DisabledAt is null
        && (person.Role == InstallationRole.Administrator
            || await session.Context.Installations.AnyAsync(static installation => installation.PasswordSignIn, cancellationToken));
}
