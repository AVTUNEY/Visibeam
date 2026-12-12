using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class SignInService(WebDataSource database, TimeProvider clock)
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    private static readonly TimeSpan _touchInterval = TimeSpan.FromMinutes(10);

    private readonly Passwords _passwords = new();

    public async Task<string?> SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var normalized = email.Trim().ToLowerInvariant();
        var person = await session.Context.People.SingleOrDefaultAsync(item => item.Email == normalized, cancellationToken);
        if (!_passwords.Verify(person?.PasswordHash, password, out var needsRehash))
        {
            return null;
        }

        if (needsRehash)
        {
            person!.PasswordHash = _passwords.Hash(password);
        }

        var now = clock.GetUtcNow();
        var token = AccessTokens.Create();
        session.Context.Add(new SignInSession
        {
            Id = Guid.CreateVersion7(now),
            PersonId = person!.Id,
            TokenHash = AccessTokens.Hash(token),
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now + SessionLifetime,
        });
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
        if (now - signIn.LastSeenAt > _touchInterval)
        {
            signIn.LastSeenAt = now;
            signIn.ExpiresAt = now + SessionLifetime;
            await session.CommitAsync(cancellationToken);
        }

        return new(person.Id, signIn.Id, person.Email, person.DisplayName, person.Theme, person.Culture, person.TimeZone);
    }

    public async Task<bool> IsActiveAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var now = clock.GetUtcNow();
        return await session.Context.SignInSessions.AnyAsync(item => item.Id == sessionId && item.ExpiresAt > now, cancellationToken);
    }

    public async Task SignOutAsync(string token, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var hash = AccessTokens.Hash(token);
        await session.Context.SignInSessions.Where(item => item.TokenHash == hash).ExecuteDeleteAsync(cancellationToken);
        await session.CommitAsync(cancellationToken);
    }
}
