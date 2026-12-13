using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal static class PlacedColumns
{
    public const string Identity = "id, workspace_id, site_id, session_id, visit_id, occurred_at";

    public const string Context =
        """
        tag, path, query, title, hostname, referrer_domain, utm_source, utm_medium, utm_campaign, utm_content, utm_term,
        browser, operating_system, device, screen, language, country, region, city
        """;

    public static async Task WriteIdentityAsync(RowWriter row, PlacedEvent placed)
    {
        var collected = placed.Event;
        await row.WriteAsync(collected.Id);
        await row.WriteAsync(collected.WorkspaceId);
        await row.WriteAsync(collected.SiteId);
        await row.WriteAsync(placed.Session.Id);
        await row.WriteAsync(placed.Visit!.Id);
        await row.WriteAsync(collected.OccurredAt);
    }

    public static async Task WriteContextAsync(RowWriter row, PlacedEvent placed)
    {
        var page = placed.Event.Page;
        await row.WriteAsync(placed.Event.Tag);
        await row.WriteAsync(page.Path);
        await row.WriteAsync(page.Query);
        await row.WriteAsync(page.Title);
        await row.WriteAsync(page.Hostname);
        await row.WriteAsync(page.ReferrerDomain);
        await row.WriteAsync(page.Campaign.Source);
        await row.WriteAsync(page.Campaign.Medium);
        await row.WriteAsync(page.Campaign.Name);
        await row.WriteAsync(page.Campaign.Content);
        await row.WriteAsync(page.Campaign.Term);
        await WriteVisitorAsync(row, placed.Session.Visitor);
    }

    private static async Task WriteVisitorAsync(RowWriter row, VisitorDetails visitor)
    {
        await row.WriteAsync(visitor.Browser);
        await row.WriteAsync(visitor.OperatingSystem);
        await row.WriteAsync(visitor.Device);
        await row.WriteAsync(visitor.Screen);
        await row.WriteAsync(visitor.Language);
        await row.WriteAsync(visitor.Country);
        await row.WriteAsync(visitor.Region);
        await row.WriteAsync(visitor.City);
    }
}
