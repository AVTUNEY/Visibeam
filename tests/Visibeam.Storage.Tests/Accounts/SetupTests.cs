using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Storage.Accounts;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Accounts;

[Collection("Installation")]
public sealed class SetupTests(TestDatabase database)
{
    private const string Password = "a long enough password";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FirstRun_CreatesTheOwnerOnce_AndOnlyWithTheCode()
    {
        var setup = new SetupService(database.Web, TimeProvider.System, NullLogger<SetupService>.Instance);
        var clock = new FakeTimeProvider(DateTimeOffset.Parse("2026-03-10T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        var signIn = new SignInService(database.Web, clock);
        await database.ExecuteAsync("update installation set completed_at = null");
        var code = await setup.IssueCodeAsync(Token);
        var request = new SetupRequest(code!, "Nino@Example.com", "Nino", Password, "Café Tbilisi");

        Assert.Equal(SetupProblem.WrongCode, await setup.CompleteAsync(request with { Code = "WRONG" }, Token));
        Assert.Equal(SetupProblem.PasswordTooShort, await setup.CompleteAsync(request with { Password = "short" }, Token));
        Assert.False(await setup.IsCompletedAsync(Token));
        Assert.Equal(SetupProblem.None, await setup.CompleteAsync(request, Token));
        Assert.True(await setup.IsCompletedAsync(Token));
        Assert.Equal(SetupProblem.AlreadyCompleted, await setup.CompleteAsync(request, Token));
        Assert.Null(await setup.IssueCodeAsync(Token));

        Assert.Null(await signIn.SignInAsync("nino@example.com", "wrong password here", Token));
        Assert.Null(await signIn.SignInAsync("nobody@example.com", Password, Token));
        var token = await signIn.SignInAsync(" NINO@example.com", Password, Token);
        var person = await signIn.FindPersonAsync(token!, Token);
        var workspace = Assert.Single(await database.Workspaces.ForPersonAsync(person!.Id, Token));
        Assert.Equal("cafe-tbilisi", workspace.Slug);

        clock.Advance(SignInService.SessionLifetime + TimeSpan.FromSeconds(1));
        Assert.Null(await signIn.FindPersonAsync(token!, Token));

        var second = await signIn.SignInAsync("nino@example.com", Password, Token);
        await signIn.SignOutAsync(second!, Token);
        Assert.Null(await signIn.FindPersonAsync(second!, Token));
    }
}
