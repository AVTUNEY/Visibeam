using Visibeam.Analytics.Conversions;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.SavedReports;

public sealed class SavedReportChoices(ReportAddress address, SiteContext context, SavedReportKind kind)
{
    private const string NewKey = "new";
    private const string EditKey = "edit";
    private const string ShownKey = "id";
    private const string FigureKey = "show";
    private const string FieldKey = "by";
    private const string Yes = "1";

    public static IReadOnlyList<ConversionFigure> Figures { get; } = Enum.GetValues<ConversionFigure>();

    public SavedReportKind Kind => kind;

    public bool IsNew => CanChange && address.Choice(NewKey) is not null;

    public Guid? Edited => CanChange ? Id(EditKey) : null;

    public Guid? Shown => Id(ShownKey);

    public bool CanChange => context.Access.CanManageSites;

    public bool IsEditing => IsNew || Edited is not null;

    public ConversionFigure Figure => address.Choice(FigureKey, Figures);

    public FilterField Field => address.Choice(FieldKey, ConversionFields.All);

    public string ListUrl => Start.Url;

    public string NewUrl => Start.Choose(NewKey, Yes).Url;

    private ReportAddress Start => address.On((kind == SavedReportKind.Goal ? SiteSection.Goals : SiteSection.Funnels).Path(context));

    public static SavedReport? Find(SavedReportsData data, Guid? id) => data.Reports?.FirstOrDefault(report => report.Id == id);

    public string EditUrl(Guid id) => Start.Choose(EditKey, id.ToString()).Url;

    public string ShowUrl(Guid id) => Start.Choose(ShownKey, id.ToString()).Url;

    public string Of(ConversionFigure figure) => address.Choose(FigureKey, figure, Figures).Url;

    public string Of(FilterField field) => address.Choose(FieldKey, field, ConversionFields.All).Url;

    private Guid? Id(string key) => Guid.TryParse(address.Choice(key), out var id) ? id : null;
}
