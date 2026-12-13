using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Signals;

public sealed class SignalChoices(ReportAddress address, SiteContext context, SiteSection section)
{
    private const string EditKey = "edit";
    private const string New = "new";

    public Guid? EditedId => Guid.TryParse(address.Choice(EditKey), out var id) ? id : null;

    public bool IsNew => context.Access.CanManageSites && address.Choice(EditKey) == New;

    public string ListUrl => List.Url;

    public string NewUrl => List.Choose(EditKey, New).Url;

    private ReportAddress List => address.WithoutAudience().On(section.Path(context)) with { Range = RangeSelection.Default, Comparison = ComparisonKind.PreviousPeriod };

    public string EditUrl(Guid id) => List.Choose(EditKey, id.ToString()).Url;
}
