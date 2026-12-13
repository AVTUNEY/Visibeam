using ModelContextProtocol;
using Visibeam.Storage.Keys;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Api.Reports;

namespace Visibeam.Web.Api.Tools;

internal sealed class ToolDesk(IHttpContextAccessor http, KeyPlaces places, ReportOpener opener)
{
    private const int StandardRows = 10;
    private const int MostRows = 50;
    private static readonly Dictionary<string, string?> _nothing = [];

    public KeyAccess Key => http.HttpContext!.KeyAccess();

    public static int Rows(int? limit) => limit is null or (>= 1 and <= MostRows)
        ? limit ?? StandardRows
        : throw new McpException($"limit must be between 1 and {MostRows}.");

    public Task<string> AnswerAsync<T>(ToolQuery query, Func<ApiReport, Task<Reading<T>>> read, CancellationToken cancellationToken)
        where T : class => AnswerAsync(query, _nothing, read, cancellationToken);

    public async Task<string> AnswerAsync<T>(
        ToolQuery query, IReadOnlyDictionary<string, string?> choices, Func<ApiReport, Task<Reading<T>>> read, CancellationToken cancellationToken)
        where T : class
    {
        var site = await SiteAsync(query.Site, cancellationToken);
        var report = Value(await opener.OpenAsync(site, query.ToUri(choices), cancellationToken));
        return ToolAnswer.Write(Value(await read(report)), report.Site.Name);
    }

    public async Task<ApiSite> SiteAsync(string site, CancellationToken cancellationToken)
    {
        var found = Guid.TryParse(site, out var id) ? await places.SiteAsync(Key, id, cancellationToken) : ApiProblems.NotFound;
        return found.Problem == ApiProblems.NotFound ? throw new McpException("This key sees no site with this id. Call list_sites for the ids.") : Value(found);
    }

    public Task<bool> IsClosedAsync(WorkspaceAccess access, CancellationToken cancellationToken) => places.IsClosedAsync(access, cancellationToken);

    public static T Value<T>(Reading<T> reading)
        where T : class => reading.Value ?? throw new McpException(reading.Problem!.Detail);
}
