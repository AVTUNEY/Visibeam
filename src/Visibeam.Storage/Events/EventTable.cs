using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal static class EventTable
{
    private const string Columns =
        $"""
        {PlacedColumns.Identity}, kind, channel, name, referrer_path, referrer_query, google_click_id, meta_click_id,
        microsoft_click_id, tiktok_click_id, linkedin_click_id, x_click_id, {PlacedColumns.Context}
        """;

    private static readonly StagedTable<PlacedEvent> _table = new("events", Columns, WriteRowAsync);

    public static Task WriteAsync(WriteScope scope, IReadOnlyList<PlacedEvent> events) =>
        _table.WriteAsync(scope, [.. events.Where(static placed => placed.IsActivity)]);

    private static async Task WriteRowAsync(RowWriter row, PlacedEvent placed)
    {
        var collected = placed.Event;
        await PlacedColumns.WriteIdentityAsync(row, placed);
        await row.WriteAsync((short)collected.Kind);
        await row.WriteAsync((short)collected.Page.Channel);
        await row.WriteAsync(collected.Name);
        await row.WriteAsync(collected.Page.ReferrerPath);
        await row.WriteAsync(collected.Page.ReferrerQuery);
        await WriteClickIdsAsync(row, collected.Page.Campaign);
        await PlacedColumns.WriteContextAsync(row, placed);
    }

    private static async Task WriteClickIdsAsync(RowWriter row, CampaignDetails campaign)
    {
        await row.WriteAsync(campaign.GoogleClickId);
        await row.WriteAsync(campaign.MetaClickId);
        await row.WriteAsync(campaign.MicrosoftClickId);
        await row.WriteAsync(campaign.TikTokClickId);
        await row.WriteAsync(campaign.LinkedInClickId);
        await row.WriteAsync(campaign.XClickId);
    }
}
