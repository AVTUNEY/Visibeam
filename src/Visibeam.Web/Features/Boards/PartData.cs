using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Weekly;
using Visibeam.Storage.Configuration;
using Visibeam.Web.Features.Events;
using Visibeam.Web.Features.Overview;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Realtime;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.SavedReports;
using Visibeam.Web.Features.Vitals;

namespace Visibeam.Web.Features.Boards;

public sealed record PartData(PartProblem Problem, ReportRequest? Request = null)
{
    public static PartData Words { get; } = new(PartProblem.None);

    public OverviewData? Overview { get; init; }

    public EventsData? Events { get; init; }

    public IReadOnlyList<WeeklyHour>? Weekly { get; init; }

    public RealtimeData? Now { get; init; }

    public BreakdownResult? Campaigns { get; init; }

    public SavedReport? Report { get; init; }

    public ConversionData? Conversion { get; init; }

    public RevenueData? Revenue { get; init; }

    public PropertyData? Property { get; init; }

    public VitalsData? Vitals { get; init; }

    public bool IsOpen => Now is not null || Problem != PartProblem.None || (Request is { } request && request.Scope.Range.Until > request.Now);

    public ReportState<T> State<T>(T data)
        where T : class => new(
        Request!.Address.Url, Request.Now, Request.Scope.Range, Request.Before?.Range, Request.Unit, Request.Activity, data);
}
