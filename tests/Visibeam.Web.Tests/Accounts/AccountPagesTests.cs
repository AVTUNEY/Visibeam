using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Accounts;
using Visibeam.Storage.Accounts;
using Visibeam.Testing;
using Visibeam.Web.Accounts;

namespace Visibeam.Web.Tests.Accounts;

[Trait("Category", "Docker")]
public sealed class AccountPagesTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Settings_AreSavedAndUsedByTheReports()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        var me = await TestPosts.SignInAsync(host, database, tenant);
        var overview = Paths.Overview(tenant.Access.Slug, tenant.SiteId);

        var (status, _, _) = await me.PostAsync(Paths.Account, "profile", new Dictionary<string, string>
        {
            ["Form.Name"] = "Nino",
            ["Form.Language"] = "ka",
            ["Form.Theme"] = "dark",
            ["Form.TimeZone"] = "Asia/Tbilisi",
            ["Form.FirstDay"] = "Sunday",
            ["Form.Period"] = "90d",
            ["Form.Role"] = "Administrator",
        });

        Assert.Equal(HttpStatusCode.Found, status);
        Assert.Equal(2, await database.ScalarAsync<short>($"select role from people where id = '{tenant.PersonId}'"));
        var page = await me.ReadAsync(overview);
        Assert.Contains("data-theme=\"dark\"", page, StringComparison.Ordinal);
        Assert.Contains("lang=\"ka\"", page, StringComparison.Ordinal);
        Assert.Contains("range=90d", page, StringComparison.Ordinal);
        Assert.Contains("range=7d", await me.ReadAsync($"{overview}?range=7d"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sessions_OfOthersCannotBeEnded()
    {
        await using var host = new WebHost(database);
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var me = await TestPosts.SignInAsync(host, database, mine);
        await TestPeople.SignInAsync(database, theirs);
        var session = await database.ScalarAsync<Guid>($"select id from sign_in_sessions where person_id = '{theirs.PersonId}'");

        Assert.Equal(HttpStatusCode.BadRequest, (await me.PostAsync(Paths.Account, $"end-{session}", new Dictionary<string, string>())).Status);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from sign_in_sessions where id = '{session}'"));
    }

    [Fact]
    public async Task Recovery_AnswersTheSameForEveryAddressAndSendsOneLink()
    {
        var folder = Directory.CreateTempSubdirectory("mail").FullName;
        await using var host = new WebHost(database, new() { ["Mail:Folder"] = folder, ["Mail:PublicUrl"] = "https://stats.example" });
        var person = await database.AddPersonAsync("Ada");
        await database.ExecuteAsync("update installation set completed_at = coalesce(completed_at, now())");

        var known = await ForgetAsync(host, $"{person:N}@example.test");
        var unknown = await ForgetAsync(host, "nobody@example.test");

        Assert.Equal(known, unknown);
        Assert.Contains("If there is an account with this address", known, StringComparison.Ordinal);
        var files = await WaitAsync(folder);
        var body = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(
            string.Concat((await File.ReadAllTextAsync(Assert.Single(files), Token)).Split("base64\r\n\r\n")[1].Split("\r\n\r\n")[0].Split("\r\n"))));
        Assert.Contains($"https://stats.example{Paths.Password}?key=", body, StringComparison.Ordinal);
        var link = body.Split("https://stats.example")[1].Split("\r\n")[0];

        var strange = host.CreateVisitor();
        Assert.Contains("no longer works", await strange.GetStringAsync(Paths.NewPassword("made-up"), Token), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Found, await SetAsync(host, link, "a brand new password"));
        Assert.Contains("no longer works", await strange.GetStringAsync(link, Token), StringComparison.Ordinal);
        Assert.NotNull(await host.Services.GetRequiredService<SignInService>().SignInAsync($"{person:N}@example.test", "a brand new password", Token));
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task Recovery_SaysWhenThereIsNoMail()
    {
        await using var host = new WebHost(database, new() { ["Mail:Folder"] = "", ["Mail:PublicUrl"] = "" });

        Assert.Contains("cannot send mail", await host.CreateVisitor().GetStringAsync(Paths.Forgotten, Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ViewOnlyPeople_GetNoChangesAnywhere()
    {
        await using var host = new WebHost(database);
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update people set role = {(int)InstallationRole.ViewOnly} where id = '{tenant.PersonId}'");
        var me = await TestPosts.SignInAsync(host, database, tenant);

        Assert.Equal(HttpStatusCode.OK, await me.StatusAsync(Paths.Overview(tenant.Access.Slug, tenant.SiteId)));
        Assert.Equal(HttpStatusCode.NotFound, await me.StatusAsync(Paths.Settings(tenant.Access.Slug, tenant.SiteId)));
        Assert.Contains("only administrators create workspaces", await me.ReadAsync(Paths.Join), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await me.PostAsync(Paths.Join, "create", new Dictionary<string, string> { ["Form.Name"] = "Own" })).Status);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15", "Safari, macOS")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0", "Edge, Windows")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) CriOS/140.0 Mobile/15E148 Safari/604.1", "Chrome, iPhone")]
    [InlineData("curl/8.0", null)]
    [InlineData(null, null)]
    public void Browsers_AreNamedRoughly(string? userAgent, string? expected) => Assert.Equal(expected, BrowserNames.Of(userAgent));

    private static async Task<string> ForgetAsync(WebHost host, string email)
    {
        var (_, page) = await PostAsync(host, Paths.Forgotten, "forgotten", new() { ["Form.Email"] = email });
        return page[page.IndexOf("<main", StringComparison.Ordinal)..page.IndexOf("</main>", StringComparison.Ordinal)];
    }

    private static async Task<HttpStatusCode> SetAsync(WebHost host, string link, string password) =>
        (await PostAsync(host, link, "new-password", new() { ["Form.Password"] = password })).Status;

    private static async Task<(HttpStatusCode Status, string Page)> PostAsync(WebHost host, string path, string handler, Dictionary<string, string> fields)
    {
        var visitor = host.CreateVisitor();
        var (cookie, token) = await TestForms.OpenAsync(visitor, path);
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>(fields) { ["_handler"] = handler, [TestForms.TokenField] = token }),
        };
        request.Headers.Add("Cookie", cookie);
        using var response = await visitor.SendAsync(request, Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Token));
    }

    private static async Task<string[]> WaitAsync(string folder)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (Directory.GetFiles(folder, "*.eml") is { Length: > 0 } files)
            {
                return files;
            }

            await Task.Delay(50, Token);
        }

        return [];
    }
}
