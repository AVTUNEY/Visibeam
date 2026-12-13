using Microsoft.Extensions.Localization;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Sites;
using Visibeam.Web.Features.Campaigns;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Vitals;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Boards;

public sealed class PartNames(IStringLocalizer<Text> text)
{
    public string Title(BoardPart part, PartData? data = null) => part.Title.Length > 0 ? part.Title : data?.Report?.Name ?? Standard(part, data);

    public string Kind(BoardPartKind kind) => text[$"Part{kind}"];

    public string Help(BoardPartKind kind) => text[$"Part{kind}Help"];

    public string Place(SiteKind kind) => text[kind == SiteKind.Website ? "Site" : kind.ToString()];

    private string Standard(BoardPart part, PartData? data) => part.Kind switch
    {
        BoardPartKind.Chart when part.Event is { } name => name,
        BoardPartKind.Chart => text[FigureKey(part.Figure, data?.Request?.Context.Site.Kind ?? SiteKind.Website)],
        BoardPartKind.List when part.Field is { } field => text[BoardPartLoader.KindOf(field).ToString()],
        BoardPartKind.Campaigns when part.Field is { } field => text[$"Field{field}"],
        BoardPartKind.Revenue when part.Field is { } field => text["PartRevenueBy", text[$"Field{field}"].Value],
        BoardPartKind.Property when part.Property is { } property => text["PartPropertyOf", property, part.Event!],
        BoardPartKind.Vital when part.Vital is { } vital => text[$"Vital{vital}"],
        BoardPartKind.Words => "",
        _ => text[$"Part{part.Kind}"],
    };

    public static string FigureKey(BoardFigure figure, SiteKind site) => figure == BoardFigure.Views ? Overview.OverviewChoices.ViewsKeyOf(site) : figure.ToString();

    public string FieldName(BoardPartKind kind, Domain.Reporting.FilterField field) =>
        text[kind == BoardPartKind.Campaigns ? CampaignViews.ShortName($"{field}") : kind == BoardPartKind.List ? BoardPartLoader.KindOf(field).ToString() : $"Field{field}"];

    public static string? ReportUrl(BoardPart part, ReportAddress address, SiteContext context)
    {
        var section = part.Kind switch
        {
            BoardPartKind.Figures or BoardPartKind.Map => SiteSection.Overview,
            BoardPartKind.Chart => part.Figure == BoardFigure.Events ? SiteSection.Events : SiteSection.Overview,
            BoardPartKind.Weekly => SiteSection.Sessions,
            BoardPartKind.Now => SiteSection.Realtime,
            BoardPartKind.Goal => SiteSection.Goals,
            BoardPartKind.Funnel => SiteSection.Funnels,
            BoardPartKind.Campaigns => SiteSection.Campaigns,
            BoardPartKind.Revenue => SiteSection.Revenue,
            BoardPartKind.Property => SiteSection.Events,
            BoardPartKind.Vital => SiteSection.Vitals,
            _ => null,
        };
        return part.Kind == BoardPartKind.List && part.Field is { } field
            ? address.On(Paths.List(context.Access.Slug, context.Site.Id, BoardPartLoader.KindOf(field))).Url
            : section is null ? null : Detailed(part, address.On(section.Path(context))).Url;
    }

    private static ReportAddress Detailed(BoardPart part, ReportAddress address) => part.Kind switch
    {
        BoardPartKind.Chart or BoardPartKind.Property => address.Choose(Events.EventChoices.EventKey, part.Event),
        BoardPartKind.Goal or BoardPartKind.Funnel => address.Choose("id", part.ReportId?.ToString()),
        BoardPartKind.Vital => address.Choose("vital", part.Vital?.ToString().ToLowerInvariant()),
        _ => address,
    };
}
