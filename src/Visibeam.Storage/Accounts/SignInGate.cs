using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.SecondFactors;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

internal static class SignInGate
{
    public static async Task<SignInOutcome> PassAsync(
        DatabaseSession session, Person person, string? browser, string? provider, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var isOn = await SecondFactorPolicy.IsOnAsync(session, person.Id, cancellationToken);
        if (!isOn && !await SecondFactorPolicy.IsRequiredAsync(session, person, cancellationToken))
        {
            return new(SignInStep.Done, Start(session, person, browser, provider, now));
        }

        await session.Context.SignInChallenges.Where(item => item.PersonId == person.Id && item.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
        var token = AccessTokens.Create();
        session.Context.Add(new SignInChallenge
        {
            Id = Guid.CreateVersion7(now),
            PersonId = person.Id,
            TokenHash = AccessTokens.Hash(token),
            Browser = browser,
            Provider = provider,
            CreatedAt = now,
            ExpiresAt = now + SecondStepService.ChallengeLifetime,
        });
        return new(isOn ? SignInStep.Code : SignInStep.Setup, token);
    }

    public static string Start(DatabaseSession session, Person person, string? browser, string? provider, DateTimeOffset now)
    {
        var token = AccessTokens.Create();
        session.Context.Add(new SignInSession
        {
            Id = Guid.CreateVersion7(now),
            PersonId = person.Id,
            TokenHash = AccessTokens.Hash(token),
            Browser = browser,
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now + SignInService.SessionLifetime,
        });
        session.Record(now, new(person.Id, person.DisplayName), new(AuditAction.SignedIn, null, null, provider));
        return token;
    }

    public static async Task EndAllAsync(DatabaseSession session, Guid personId, Guid? except, CancellationToken cancellationToken)
    {
        await session.Context.SignInSessions.Where(item => item.PersonId == personId && item.Id != except).ExecuteDeleteAsync(cancellationToken);
        await session.Context.SignInChallenges.Where(item => item.PersonId == personId).ExecuteDeleteAsync(cancellationToken);
    }
}
