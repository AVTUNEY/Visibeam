namespace Visibeam.Web.Api.Contracts;

internal sealed record WeeklyVisitors(DayOfWeek Day, int Hour, long Visitors);
