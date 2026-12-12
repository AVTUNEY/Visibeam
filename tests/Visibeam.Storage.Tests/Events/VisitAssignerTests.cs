using Visibeam.Ingestion.Events;
using Visibeam.Storage.Events;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Events;

public sealed class VisitAssignerTests(TestDatabase database)
{
    [Theory]
    [InlineData(new[] { 0, 10, 40, 70 }, 1)]
    [InlineData(new[] { 0, 31 }, 2)]
    [InlineData(new[] { 0, 30 }, 1)]
    [InlineData(new[] { 55, 65 }, 1)]
    [InlineData(new[] { 0, 45, 90 }, 3)]
    public async Task Assign_EndsAVisitAfterThirtyMinutesWithoutActivity(int[] minutes, int expectedVisits)
    {
        var tenant = await database.CreateTenantAsync();
        var builder = new EventBuilder(tenant);
        var assigner = new VisitAssigner();
        var events = minutes.Select(minute => builder.View(minute)).Select(Placed);

        foreach (var placed in events)
        {
            assigner.Assign(placed);
        }

        Assert.Equal(expectedVisits, assigner.Touched.Count);
    }

    [Theory]
    [InlineData(new[] { 0, 40, 42, 20, 44, 46 })]
    public async Task Assign_KeepsTheLaterVisitGoing_AfterALateEventFilledTheGap(int[] minutes)
    {
        var builder = new EventBuilder(await database.CreateTenantAsync());
        var assigner = new VisitAssigner();

        var visits = minutes.Select(minute => Assign(assigner, builder.View(minute))).ToArray();

        Assert.Equal(visits[0], visits[3]);
        Assert.NotEqual(visits[0], visits[1]);
        Assert.All([visits[2], visits[4], visits[5]], visit => Assert.Equal(visits[1], visit));
    }

    private static VisitState Assign(VisitAssigner assigner, CollectedEvent collected)
    {
        var placed = Placed(collected);
        assigner.Assign(placed);
        return placed.Visit!;
    }

    private static PlacedEvent Placed(CollectedEvent collected) => new(collected)
    {
        Session = new(new(collected.SessionKey, collected.WorkspaceId, collected.SiteId, null, collected.Visitor, collected.OccurredAt, collected.OccurredAt)),
    };
}
