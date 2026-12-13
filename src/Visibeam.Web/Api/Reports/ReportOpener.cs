using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Api.Reports;

internal sealed class ReportOpener(SiteContexts contexts, ReportRunner runner, TenantSessions sessions, IStringLocalizer<Text> text)
{
    private const string ZoneKey = "zone";

    public Task<Reading<ApiReport>> OpenAsync(HttpContext http) => OpenAsync(http.Site(), new Uri(http.Request.GetEncodedUrl()), http.RequestAborted);

    public async Task<Reading<ApiReport>> OpenAsync(ApiSite site, Uri wanted, CancellationToken cancellationToken)
    {
        var address = ReportAddress.Parse(wanted);
        var query = QueryHelpers.ParseQuery(wanted.Query);
        if (ReportRules.Check(query, address) is { } problem)
        {
            return problem;
        }

        var zone = query.TryGetValue(ZoneKey, out var name) ? TimeZoneNames.Find(name) : TimeZoneInfo.Utc;
        if (zone is null)
        {
            return ReportRules.Invalid("problem.Zone", name.ToString());
        }

        if (await contexts.OpenAsync(site.Access, site.Id, zone.Id, cancellationToken) is not { } context)
        {
            return ApiProblems.NotFound;
        }

        return context.Misses(address)
            ? ApiProblems.Invalid(ApiTexts.Of("problem.Audience"))
            : new ApiReport(sessions, await runner.PrepareAsync(context, address, cancellationToken), text, cancellationToken);
    }
}
