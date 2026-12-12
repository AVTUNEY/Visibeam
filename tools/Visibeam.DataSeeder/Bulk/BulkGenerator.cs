using System.Buffers.Binary;
using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkGenerator(BulkPlan plan)
{
    private const double SecondVisitChance = 0.28;
    private const double BounceChance = 0.42;
    private const double VisitEndChance = 0.28;
    private const double ActionChance = 0.14;
    private const double MeanDaysBetweenVisits = 5;
    private const double MeanSecondsBetweenEvents = 50;
    private const double LongestPauseSeconds = 1700;
    private const int MostEventsPerVisit = 60;
    private const int GuidLength = 16;
    private const long VersionSeven = 0x7000;

    private static readonly Weighted<int> _hours = DayShape.Hours(DayShape.Evenings);

    public BulkMonth Generate(DateOnly month)
    {
        var target = new BulkMonth(month);
        for (var site = 0; site < plan.Sites.Count; site++)
        {
            Fill(target, (byte)site);
        }

        target.Events.Sort(static (left, right) => left.At.CompareTo(right.At));
        return target;
    }

    private void Fill(BulkMonth target, byte site)
    {
        var random = Seeds.Create(plan.Options.Seed, target.Month.DayNumber, site);
        var pages = new BulkPages(plan.Sites[site].Pages);
        var days = plan.DaysOf(target.Month);
        var end = End(target.Month);
        var wanted = target.Events.Count + plan.EventsOf(plan.Sites[site], target.Month);
        while (target.Events.Count < wanted)
        {
            AddSession(target, random, pages, site, Moment(random, days.Pick(random), end), end, wanted);
        }
    }

    private static void AddSession(BulkMonth target, Random random, BulkPages pages, byte site, long at, long end, int wanted)
    {
        var client = BulkCatalog.Clients.PickIndex(random);
        target.Sessions.Add(new()
        {
            Id = random.NextGuid(),
            Site = site,
            Client = (byte)client,
            Screen = (byte)random.Next(BulkCatalog.Clients.Values[client].Screens.Count),
            Place = (byte)BulkCatalog.Places.PickIndex(random),
            FirstAt = at,
        });
        var last = at;
        do
        {
            last = AddVisit(target, random, pages, at, end, wanted);
            at = Whole(last + TimeSpan.TicksPerHour + (long)(random.Exponential(MeanDaysBetweenVisits) * TimeSpan.TicksPerDay));
        }
        while (at < end && target.Events.Count < wanted && random.Chance(SecondVisitChance));
        var session = target.Sessions[^1];
        session.LastAt = last;
        target.Sessions[^1] = session;
    }

    private static long AddVisit(BulkMonth target, Random random, BulkPages pages, long at, long end, int wanted)
    {
        var length = random.Chance(BounceChance) ? 1 : 1 + random.Geometric(VisitEndChance, MostEventsPerVisit);
        var visit = new BulkVisit
        {
            Id = VisitId(at, random),
            Session = target.Sessions.Count - 1,
            StartedAt = at,
            EndedAt = at,
        };
        for (var position = 0; position < length && at < end && target.Events.Count < wanted; position++)
        {
            var isAction = position > 0 && random.Chance(ActionChance);
            target.Events.Add(new()
            {
                Id = random.NextGuid(),
                At = at,
                Session = visit.Session,
                Visit = target.Visits.Count,
                Page = pages.Pick(random),
                Source = position == 0 ? (byte)BulkCatalog.Sources.PickIndex(random) : (byte)0,
                Action = isAction ? (byte)BulkCatalog.Actions.PickIndex(random) : BulkEvent.NoAction,
            });
            visit.Views += isAction ? 0 : 1;
            visit.CustomEvents += isAction ? 1 : 0;
            visit.EndedAt = at;
            at += Whole((long)(Math.Min(LongestPauseSeconds, 1 + random.Exponential(MeanSecondsBetweenEvents)) * TimeSpan.TicksPerSecond));
        }

        target.Visits.Add(visit);
        return visit.EndedAt;
    }

    private static Guid VisitId(long at, Random random)
    {
        Span<byte> bytes = stackalloc byte[GuidLength];
        random.NextGuid().TryWriteBytes(bytes, bigEndian: true, out _);
        BinaryPrimitives.WriteInt64BigEndian(bytes, (new DateTimeOffset(at, TimeSpan.Zero).ToUnixTimeMilliseconds() << 16) | VersionSeven | (uint)bytes[7]);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new(bytes, bigEndian: true);
    }

    private static long Moment(Random random, DateOnly day, long end)
    {
        var start = day.ToDateTime(TimeOnly.MinValue).Ticks;
        var at = start + (_hours.Pick(random) * TimeSpan.TicksPerHour) + (long)(random.NextDouble() * TimeSpan.TicksPerHour);
        return Whole(at < end ? at : start + (long)(random.NextDouble() * (end - start)));
    }

    private static long Whole(long ticks) => ticks / TimeSpan.TicksPerMicrosecond * TimeSpan.TicksPerMicrosecond;

    private long End(DateOnly month) => Math.Min(month.AddMonths(1).ToDateTime(TimeOnly.MinValue).Ticks, plan.Options.Until.UtcTicks);
}
