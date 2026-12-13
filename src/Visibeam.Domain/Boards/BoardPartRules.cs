using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;

namespace Visibeam.Domain.Boards;

public static class BoardPartRules
{
    private const int LongestCurrency = 10;

    private static readonly BoardPartKind[] _ofEverySite = [BoardPartKind.Figures, BoardPartKind.Chart, BoardPartKind.List, BoardPartKind.Map, BoardPartKind.Weekly, BoardPartKind.Now];

    private static readonly FilterField[] _listsOfEverySite =
    [
        FilterField.Channel, FilterField.Referrer, FilterField.ReferrerBrand, FilterField.Country, FilterField.Region, FilterField.City,
        FilterField.Device, FilterField.Browser, FilterField.OperatingSystem,
    ];

    private static readonly FilterField[] _listsOfWebsites =
    [
        FilterField.Path, FilterField.EntryPage, FilterField.ExitPage, FilterField.Title, FilterField.Query, .. _listsOfEverySite,
        FilterField.Language, FilterField.Screen, FilterField.Hostname, FilterField.Tag,
    ];

    private static readonly FilterField[] _campaigns =
        [FilterField.CampaignSource, FilterField.CampaignMedium, FilterField.CampaignName, FilterField.CampaignContent, FilterField.CampaignTerm];

    private static readonly FilterField[] _revenue =
    [
        FilterField.Channel, FilterField.Referrer, FilterField.ReferrerBrand, FilterField.EntryPage, FilterField.CampaignName, FilterField.CampaignSource,
        FilterField.Country, FilterField.Region, FilterField.City, FilterField.Device,
    ];

    public static bool NeedsSite(BoardPartKind kind) => kind != BoardPartKind.Words;

    public static bool Fits(BoardPartKind kind, SiteKind site) => site == SiteKind.Website || _ofEverySite.Contains(kind);

    public static IReadOnlyList<FilterField> Fields(BoardPartKind kind, SiteKind site) => kind switch
    {
        BoardPartKind.List => site == SiteKind.Website ? _listsOfWebsites : _listsOfEverySite,
        BoardPartKind.Campaigns => _campaigns,
        BoardPartKind.Revenue => _revenue,
        _ => [],
    };

    public static bool IsSuited(BoardPart part, SiteKind site) =>
        Fits(part.Kind, site)
        && (part.Field is not { } field || Fields(part.Kind, site).Contains(field))
        && (part.Kind != BoardPartKind.Chart || site == SiteKind.Website || part.Figure != BoardFigure.Events);

    public static bool IsComplete(BoardPart part) =>
        Enum.IsDefined(part.Kind)
        && Enum.IsDefined(part.Width)
        && Enum.IsDefined(part.Height)
        && part.Title.Length <= BoardPart.LongestTitle
        && NeedsSite(part.Kind) == part.SiteId is not null
        && HasWhatItNeeds(part);

    private static bool HasWhatItNeeds(BoardPart part) => part.Kind switch
    {
        BoardPartKind.Chart => Enum.IsDefined(part.Figure) && part.Event is not { Length: > FieldLengths.EventName },
        BoardPartKind.List or BoardPartKind.Campaigns => part.Field is not null,
        BoardPartKind.Goal or BoardPartKind.Funnel => part.ReportId is not null,
        BoardPartKind.Revenue => part.Currency is null or { Length: > 0 and <= LongestCurrency },
        BoardPartKind.Property => IsText(part.Event) && IsText(part.Property) && part.PropertyKind is { } kind && Enum.IsDefined(kind),
        BoardPartKind.Vital => part.Vital is { } vital && Enum.IsDefined(vital),
        BoardPartKind.Words => part.Words is { Length: > 0 and <= BoardPart.LongestWords },
        _ => true,
    };

    private static bool IsText(string? value) => value is { Length: > 0 and <= FieldLengths.PropertyKey };
}
