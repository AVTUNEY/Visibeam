using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class AccountService(WebDataSource database, TimeProvider clock)
{
    public const int LongestName = 100;

    private readonly Passwords _passwords = new();

    public async Task<AccountProblem> SaveProfileAsync(Guid personId, ProfileDraft draft, CancellationToken cancellationToken)
    {
        if (draft.Name.Trim().Length is 0 or > LongestName)
        {
            return AccountProblem.NameRequired;
        }

        if ((draft.TimeZone is not null && TimeZoneNames.Find(draft.TimeZone) is null)
            || (draft.StandardRange is not null && RangeSelection.Parse(draft.StandardRange)?.Preset is null)
            || (draft.FirstDayOfWeek is { } day && !Enum.IsDefined(day)))
        {
            return AccountProblem.UnknownChoice;
        }

        return await ChangeAsync(
            personId,
            person =>
            {
                person.DisplayName = draft.Name.Trim();
                person.Theme = draft.Theme;
                person.Culture = draft.Culture;
                person.TimeZone = draft.TimeZone;
                person.FirstDayOfWeek = (short?)draft.FirstDayOfWeek;
                person.StandardRange = draft.StandardRange;
            },
            cancellationToken);
    }

    public Task<AccountProblem> SetThemeAsync(Guid personId, string theme, CancellationToken cancellationToken) =>
        ChangeAsync(personId, person => person.Theme = theme, cancellationToken);

    public Task<AccountProblem> SetCultureAsync(Guid personId, string culture, CancellationToken cancellationToken) =>
        ChangeAsync(personId, person => person.Culture = culture, cancellationToken);

    public async Task<AccountProblem> ChangePasswordAsync(
        Guid personId, Guid sessionId, string current, string replacement, CancellationToken cancellationToken)
    {
        if (!Passwords.IsAcceptable(replacement))
        {
            return AccountProblem.PasswordTooShort;
        }

        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await session.Context.People.SingleOrDefaultAsync(item => item.Id == personId, cancellationToken) is not { } person)
        {
            return AccountProblem.NotFound;
        }

        if (!_passwords.Verify(person.PasswordHash, current, out _))
        {
            return AccountProblem.WrongPassword;
        }

        person.PasswordHash = _passwords.Hash(replacement);
        await session.Context.SignInSessions.Where(item => item.PersonId == personId && item.Id != sessionId).ExecuteDeleteAsync(cancellationToken);
        await session.Context.PasswordLinks.Where(link => link.PersonId == personId).ExecuteDeleteAsync(cancellationToken);
        session.Record(clock.GetUtcNow(), new(person.Id, person.DisplayName), new(AuditAction.PasswordChanged));
        await session.CommitAsync(cancellationToken);
        return AccountProblem.None;
    }

    public async Task<IReadOnlyList<OpenSession>> SessionsAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var now = clock.GetUtcNow();
        return await session.Context.SignInSessions
            .Where(item => item.PersonId == personId && item.ExpiresAt > now)
            .OrderByDescending(static item => item.LastSeenAt).ThenBy(static item => item.Id)
            .Select(static item => new OpenSession(item.Id, item.Browser, item.CreatedAt, item.LastSeenAt))
            .ToListAsync(cancellationToken);
    }

    public Task EndSessionAsync(Guid personId, Guid sessionId, CancellationToken cancellationToken) =>
        EndAsync(personId, sessions => sessions.Where(item => item.Id == sessionId), cancellationToken);

    public Task EndOtherSessionsAsync(Guid personId, Guid sessionId, CancellationToken cancellationToken) =>
        EndAsync(personId, sessions => sessions.Where(item => item.Id != sessionId), cancellationToken);

    private async Task EndAsync(Guid personId, Func<IQueryable<SignInSession>, IQueryable<SignInSession>> chosen, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var ended = await chosen(session.Context.SignInSessions.Where(item => item.PersonId == personId)).ExecuteDeleteAsync(cancellationToken);
        if (ended > 0)
        {
            var name = await session.Context.People.Where(item => item.Id == personId).Select(static item => item.DisplayName).SingleAsync(cancellationToken);
            session.Record(clock.GetUtcNow(), new(personId, name), new(AuditAction.SessionsEnded));
        }

        await session.CommitAsync(cancellationToken);
    }

    private async Task<AccountProblem> ChangeAsync(Guid personId, Action<Person> change, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await session.Context.People.SingleOrDefaultAsync(item => item.Id == personId, cancellationToken) is not { } person)
        {
            return AccountProblem.NotFound;
        }

        change(person);
        await session.CommitAsync(cancellationToken);
        return AccountProblem.None;
    }
}
