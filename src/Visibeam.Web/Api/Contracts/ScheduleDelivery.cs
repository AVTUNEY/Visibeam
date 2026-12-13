using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record ScheduleDelivery(Guid Id, Guid ScheduleId, DateTimeOffset From, DateTimeOffset Until, bool IsScheduled, int Recipients, DateTimeOffset SentAt)
{
    public static ScheduleDelivery Of(ReportDelivery delivery) => new(
        delivery.Id, delivery.ScheduleId, delivery.PeriodFrom, delivery.PeriodUntil, delivery.IsScheduled, delivery.Recipients, delivery.SentAt);
}
