using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed partial class SetupService(WebDataSource database, TimeProvider clock, ILogger<SetupService> logger)
{
    private readonly Passwords _passwords = new();

    public async Task<bool> IsCompletedAsync(CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        return await session.Context.Installations.AnyAsync(static item => item.CompletedAt != null, cancellationToken);
    }

    public async Task<string?> IssueCodeAsync(CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var installation = await LockInstallationAsync(session, cancellationToken);
        if (installation.CompletedAt is not null)
        {
            return null;
        }

        var code = AccessTokens.CreateSetupCode();
        installation.SetupCodeHash = AccessTokens.Hash(code);
        await session.CommitAsync(cancellationToken);
        SetupCodeIssued(code);
        return code;
    }

    public async Task<SetupProblem> CompleteAsync(SetupRequest request, CancellationToken cancellationToken)
    {
        var problem = Validate(request);
        if (problem != SetupProblem.None)
        {
            return problem;
        }

        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var installation = await LockInstallationAsync(session, cancellationToken);
        if (installation.CompletedAt is not null)
        {
            return SetupProblem.AlreadyCompleted;
        }

        if (!AccessTokens.Matches(request.Code.Trim().ToUpperInvariant(), installation.SetupCodeHash))
        {
            return SetupProblem.WrongCode;
        }

        await CreateOwnerAsync(session, request, cancellationToken);
        installation.CompletedAt = clock.GetUtcNow();
        installation.SetupCodeHash = null;
        await session.CommitAsync(cancellationToken);
        return SetupProblem.None;
    }

    private static Task<Installation> LockInstallationAsync(DatabaseSession session, CancellationToken cancellationToken) =>
        session.Context.Installations.FromSql($"select * from installation for update").SingleAsync(cancellationToken);

    private async Task CreateOwnerAsync(DatabaseSession session, SetupRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var person = new Person
        {
            Id = Guid.CreateVersion7(now),
            Email = request.Email.Trim().ToLowerInvariant(),
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = _passwords.Hash(request.Password),
            CreatedAt = now,
        };
        var name = request.WorkspaceName.Trim();
        var workspace = new Workspace { Id = Guid.CreateVersion7(now), Name = name, Slug = WorkspaceSlug.From(name), CreatedAt = now };
        await session.SetScopeAsync(DatabaseScopes.Workspace, workspace.Id, cancellationToken);
        session.Context.Add(person);
        session.Context.Add(workspace);
        await session.Context.SaveChangesAsync(cancellationToken);
        session.Context.Add(new Membership { WorkspaceId = workspace.Id, PersonId = person.Id, Role = WorkspaceRole.Owner, CreatedAt = now });
    }

    private static SetupProblem Validate(SetupRequest request) => request switch
    {
        { Email: var email } when !IsEmail(email) => SetupProblem.InvalidEmail,
        { DisplayName: var name } when string.IsNullOrWhiteSpace(name) => SetupProblem.NameRequired,
        { WorkspaceName: var name } when string.IsNullOrWhiteSpace(name) => SetupProblem.WorkspaceRequired,
        { Password.Length: < Passwords.ShortestPassword or > Passwords.LongestPassword } => SetupProblem.PasswordTooShort,
        _ => SetupProblem.None,
    };

    private static bool IsEmail(string value)
    {
        var text = value.Trim();
        var at = text.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at == text.LastIndexOf('@') && at < text.Length - 1 && !text.Any(char.IsWhiteSpace);
    }

    [LoggerMessage(2101, LogLevel.Warning, "This installation has no owner yet. Open the set-up page and enter this one-time code: {Code}")]
    private partial void SetupCodeIssued(string code);
}
