using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Breakdown;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Campaigns;

public static class CampaignViews
{
    private const string Key = "by";
    private const string Prefix = "Campaign";

    public static IReadOnlyList<CampaignView> All { get; } = Enum.GetValues<CampaignView>();

    public static CampaignView Of(ReportAddress address) => address.Choice(Key, All);

    public static ReportAddress Choose(ReportAddress address, CampaignView view) => address.On(address.Path).Choose(Key, view, All);

    public static BreakdownChoices Choices(ReportAddress address) => new(address, Fields(Of(address)), keepsEmpty: true, needsAnyValue: true);

    public static string ShortName(string field) =>
        field.StartsWith(Prefix, StringComparison.Ordinal) ? $"{nameof(SiteSection.Campaigns)}{field[Prefix.Length..]}" : $"Field{field}";

    private static IReadOnlyList<FilterField> Fields(CampaignView view) => view switch
    {
        CampaignView.Source => [FilterField.CampaignSource],
        CampaignView.Medium => [FilterField.CampaignMedium],
        CampaignView.Name => [FilterField.CampaignName],
        CampaignView.Content => [FilterField.CampaignContent],
        CampaignView.Term => [FilterField.CampaignTerm],
        CampaignView.SourceMedium => [FilterField.CampaignSource, FilterField.CampaignMedium],
        CampaignView.NameSource => [FilterField.CampaignName, FilterField.CampaignSource],
        _ => throw new ArgumentOutOfRangeException(nameof(view), view, "The view has no fields."),
    };
}
