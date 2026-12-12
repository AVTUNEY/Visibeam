using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Visibeam.Conformance.Comparing;
using Visibeam.Testing;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceProduct(string name, TestDatabase database, ReferenceReports reports) : IProduct
{
    private const string UserName = "admin";
    private const string Password = "reference";

    private readonly ReferenceContainer _container = new(name, database);
    private readonly HttpClient _http = new();

    public string Name => name;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await _container.StartAsync(cancellationToken);
        _http.BaseAddress = _container.Address;
        var signedIn = await PostAsync("/api/auth/login", new { username = UserName, password = Password }, cancellationToken);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", signedIn.GetProperty("token").GetString());
    }

    public async Task<ISite> CreateSiteAsync(string name, bool carriesToken, CancellationToken cancellationToken)
    {
        var site = await PostAsync("/api/websites", new { name, domain = Scenarios.ConformanceCase.DefaultHost }, cancellationToken);
        return new ReferenceSite(_http, site.GetProperty("id").GetString()!, carriesToken, reports);
    }

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        await _container.DisposeAsync();
    }

    private async Task<JsonElement> PostAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var response = await _http.PostAsJsonAsync(path, body, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        return response.IsSuccessStatusCode
            ? JsonElement.Parse(text)
            : throw new HttpRequestException($"{name} answered {(int)response.StatusCode} to {path}: {text}");
    }
}
