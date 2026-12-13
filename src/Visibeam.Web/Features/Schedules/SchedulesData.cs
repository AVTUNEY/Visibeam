using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;

namespace Visibeam.Web.Features.Schedules;

public sealed record SchedulesData(IReadOnlyList<ReportSchedule>? Schedules, IReadOnlyList<ReportDelivery>? Deliveries, IReadOnlyList<SignalMember>? Members, string? ZoneId);
