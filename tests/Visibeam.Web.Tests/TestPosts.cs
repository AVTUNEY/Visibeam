using System.Net;
using Visibeam.Testing;

namespace Visibeam.Web.Tests;

internal sealed class TestPosts(WebHost host, string session)
{
    public static async Task<TestPosts> SignInAsync(WebHost host, TestDatabase database, TestTenant tenant) =>
        new(host, await TestPeople.SignInAsync(database, tenant));

    public async Task<HttpStatusCode> StatusAsync(string path)
    {
        using var response = await host.CreateVisitor(session).GetAsync(path, CancellationToken.None);
        return response.StatusCode;
    }

    public Task<string> ReadAsync(string path) => host.CreateVisitor(session).GetStringAsync(path, CancellationToken.None);

    public async Task<(HttpStatusCode Status, string Page, string? Location)> PostAsync(
        string path, string handler, IReadOnlyDictionary<string, string> fields, string tokenFrom = Paths.Account)
    {
        var (cookie, token) = await TestForms.OpenAsync(host.CreateVisitor(session), tokenFrom);
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>(fields) { ["_handler"] = handler, [TestForms.TokenField] = token }),
        };
        request.Headers.Add("Cookie", $"session={session}; {cookie}");
        using var response = await host.CreateVisitor().SendAsync(request, CancellationToken.None);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(CancellationToken.None), response.Headers.Location?.OriginalString);
    }
}
