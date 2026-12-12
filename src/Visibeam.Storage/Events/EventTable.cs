using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal static class EventTable
{
    private const string Columns =
        """
        id, workspace_id, site_id, session_id, visit_id, occurred_at, kind, channel, name, tag, path, query, title, hostname,
        referrer_domain, referrer_path, referrer_query, utm_source, utm_medium, utm_campaign, utm_content, utm_term, google_click_id,
        meta_click_id, microsoft_click_id, tiktok_click_id, linkedin_click_id, x_click_id, browser, operating_system, device, screen,
        language, country, region, city
        """;

    private static readonly StagedTable<PlacedEvent> _table = new("events", Columns, WriteRowAsync);

    public static Task WriteAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events) =>
        _table.WriteAsync(scope, [.. events.Where(static placed => placed.IsActivity)]);

    private static async Task WriteRowAsync(RowWriter row, PlacedEvent placed)
    {
        var collected = placed.Event;
        await row.WriteAsync(collected.Id);
        await row.WriteAsync(collected.WorkspaceId);
        await row.WriteAsync(collected.SiteId);
        await row.WriteAsync(placed.Session.Id);
        await row.WriteAsync(placed.Visit!.Id);
        await row.WriteAsync(collected.OccurredAt);
        await row.WriteAsync((short)collected.Kind);
        await row.WriteAsync((short)collected.Page.Channel);
        await row.WriteAsync(collected.Name);
        await row.WriteAsync(collected.Tag);
        await WritePageAsync(row, collected.Page);
        await WriteCampaignAsync(row, collected.Page.Campaign);
        await WriteVisitorAsync(row, placed.Session.Visitor);
    }

    private static async Task WritePageAsync(RowWriter row, PageDetails page)
    {
        await row.WriteAsync(page.Path);
        await row.WriteAsync(page.Query);
        await row.WriteAsync(page.Title);
        await row.WriteAsync(page.Hostname);
        await row.WriteAsync(page.ReferrerDomain);
        await row.WriteAsync(page.ReferrerPath);
        await row.WriteAsync(page.ReferrerQuery);
    }

    private static async Task WriteCampaignAsync(RowWriter row, CampaignDetails campaign)
    {
        await row.WriteAsync(campaign.Source);
        await row.WriteAsync(campaign.Medium);
        await row.WriteAsync(campaign.Name);
        await row.WriteAsync(campaign.Content);
        await row.WriteAsync(campaign.Term);
        await row.WriteAsync(campaign.GoogleClickId);
        await row.WriteAsync(campaign.MetaClickId);
        await row.WriteAsync(campaign.MicrosoftClickId);
        await row.WriteAsync(campaign.TikTokClickId);
        await row.WriteAsync(campaign.LinkedInClickId);
        await row.WriteAsync(campaign.XClickId);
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
