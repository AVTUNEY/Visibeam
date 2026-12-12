using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Realtime;

public static class RealtimeWindow
{
    private const int Minutes = 30;
    private const int ActiveMinutes = 5;

    public static DateRange Recent(DateTimeOffset now) =>
        new(new DateTimeOffset(now.Ticks - (now.Ticks % TimeSpan.TicksPerMinute), now.Offset).AddMinutes(1 - Minutes), End(now));

    public static DateRange Active(DateTimeOffset now) => new(now.AddMinutes(-ActiveMinutes), End(now));

    private static DateTimeOffset End(DateTimeOffset now) => now.AddTicks(TimeSpan.TicksPerMicrosecond);
}
