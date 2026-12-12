using Visibeam.Analytics.Attribution;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Attribution;

public sealed class AttributionChoices(ReportAddress address)
{
    public const string CampaignKey = "campaigns";
    public const string DetailKey = "details";

    private const string KindKey = "goal";
    private const string ValueKey = "is";
    private const string ModelKey = "model";

    public static IReadOnlyList<ConversionKind> Kinds { get; } = Enum.GetValues<ConversionKind>();

    public static IReadOnlyList<AttributionModel> Models { get; } = Enum.GetValues<AttributionModel>();

    public static IReadOnlyList<AttributionSource> CampaignLists { get; } =
        [AttributionSource.CampaignName, AttributionSource.CampaignSource, AttributionSource.CampaignMedium];

    public static IReadOnlyList<AttributionSource> DetailLists { get; } = [AttributionSource.CampaignContent, AttributionSource.CampaignTerm];

    public ConversionKind Kind => address.Choice(KindKey, Kinds);

    public AttributionModel Model => address.Choice(ModelKey, Models);

    public Conversion? Conversion => address.Choice(ValueKey) is { } value ? new(Kind, value) : null;

    public ReportAddress Of(ConversionKind kind) => Choose(kind, null);

    public ReportAddress Of(AttributionModel model) => address.Choose(ModelKey, model, Models);

    public ReportAddress Choose(ConversionKind kind, string? value) => address.Choose(KindKey, kind, Kinds).Choose(ValueKey, value?.Trim());
}
