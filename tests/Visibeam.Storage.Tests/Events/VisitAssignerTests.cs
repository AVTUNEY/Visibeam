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
        var events = minutes.Select(minute => builder.View(minute)).Select(static collected => new PlacedEvent(collected)
        {
            Session = new(new(collected.SessionKey, collected.WorkspaceId, collected.SiteId, null, collected.Visitor, collected.OccurredAt, collected.OccurredAt)),
        });

        foreach (var placed in events)
        {
            assigner.Assign(placed);
        }

        Assert.Equal(expectedVisits, assigner.Touched.Count);
    }
}
