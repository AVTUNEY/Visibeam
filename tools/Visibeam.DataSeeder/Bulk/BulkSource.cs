using Visibeam.Domain.Events;

namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkSource(Channel Channel, string? Domain = null, string? Path = null, string? Medium = null, string? Campaign = null, string? ClickId = null)
{
    public string? Query => Medium is null ? null : $"utm_source={Domain}&utm_medium={Medium}&utm_campaign={Campaign}";
}
