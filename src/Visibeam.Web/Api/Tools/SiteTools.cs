using System.ComponentModel;
using ModelContextProtocol.Server;
using Visibeam.Analytics.Activity;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Api.Tools;

[McpServerToolType]
internal sealed class SiteTools(ToolDesk desk, SiteService sites, TrackedAddressService tracked, TenantSessions sessions, TimeProvider clock)
{
    private const int MostSites = 200;

    [McpServerTool(Name = "list_sites", Title = "Sites", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("Lists every website, short link and pixel this key may see, with the id that all other tools need. A link counts clicks and a pixel counts views; both answer the same questions as a website. The reports of closedWorkspaces cannot be read, because their payment is overdue.")]
    public async Task<string> ListAsync(CancellationToken cancellationToken)
    {
        var (found, closed) = (new List<ToolSite>(), new List<string>());
        foreach (var access in desk.Key.Workspaces)
        {
            if (await desk.IsClosedAsync(access, cancellationToken))
            {
                closed.Add(access.Name);
                continue;
            }

            Site[] all =
            [
                .. await sites.ListAsync(access, cancellationToken),
                .. await tracked.ListAsync(access, SiteKind.Link, cancellationToken),
                .. await tracked.ListAsync(access, SiteKind.Pixel, cancellationToken),
            ];
            found.AddRange(all.Select(site => new ToolSite(site.Id, site.Kind, site.Name, site.Domain, access.Name)));
        }

        return ToolAnswer.Write(new ToolSites(found.Count, [.. found.Take(MostSites)], closed), null);
    }

    [McpServerTool(Name = "get_site_status", Title = "Is a site collecting data?", ReadOnly = true, Destructive = false, OpenWorld = false)]
    [Description("When the first and the last event of a site arrived, and how many visitors were active in the last five minutes. Use it to tell 'no visitors' from 'the tracking script is missing'.")]
    public async Task<string> StatusAsync([Description(ToolTexts.Site)] string site, CancellationToken cancellationToken)
    {
        var found = await desk.SiteAsync(site, cancellationToken);
        await using var session = await sessions.OpenAsync(found.Access, cancellationToken);
        return ToolAnswer.Write(await SiteActivityQuery.RunAsync(session, found.Id, clock.GetUtcNow(), cancellationToken), found.Site.Name);
    }
}
