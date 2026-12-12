using Visibeam.Domain.Events;

namespace Visibeam.DataSeeder.Bulk;

internal sealed class BulkRows(BulkPlan plan, BulkMonth month)
{
    private const int PriceSteps = 400;
    private const decimal PriceStep = 0.5m;

    public IEnumerable<Action<BulkCopy>> Sessions() => month.Sessions.Select(session => (Action<BulkCopy>)(row => WriteSession(row, session)));

    public IEnumerable<Action<BulkCopy>> Visits() => month.Visits.Select(visit => (Action<BulkCopy>)(row => WriteVisit(row, visit)));

    public IEnumerable<Action<BulkCopy>> Events() => month.Events.Select(item => (Action<BulkCopy>)(row => WriteEvent(row, item)));

    public IEnumerable<Action<BulkCopy>> Properties()
    {
        foreach (var item in month.Events.Where(static item => item.IsCustom))
        {
            var action = BulkCatalog.Actions.Values[item.Action];
            if (action.TextKey is not null)
            {
                yield return row => WriteOwner(row, item, action).Text(action.TextKey).Small((short)PropertyKind.Text).Text(action.TextValue).Number(null).Small(0);
            }

            if (action.NumberKey is not null)
            {
                yield return row => WriteOwner(row, item, action).Text(action.NumberKey).Small((short)PropertyKind.Number).Text(null).Number(PriceOf(item)).Small(1);
            }
        }
    }

    public IEnumerable<Action<BulkCopy>> Revenue() => month.Events
        .Where(static item => item.IsCustom && BulkCatalog.Actions.Values[item.Action].IsPurchase)
        .Select(item => (Action<BulkCopy>)(row => WriteRevenue(row, item)));

    private static decimal PriceOf(BulkEvent item) => (1 + (item.Page % PriceSteps)) * PriceStep;

    private void WriteSession(BulkCopy row, BulkSession session)
    {
        row.Row().Id(session.Id);
        WriteSite(row, session);
        WriteVisitor(row, session);
        row.Moment(session.FirstAt).Moment(session.LastAt);
    }

    private void WriteVisit(BulkCopy row, BulkVisit visit)
    {
        var session = month.Sessions[visit.Session];
        row.Row().Id(visit.Id);
        WriteSite(row, session);
        row.Id(session.Id).Moment(visit.StartedAt).Moment(visit.EndedAt).Whole(visit.Views).Whole(visit.CustomEvents);
    }

    private void WriteEvent(BulkCopy row, BulkEvent item)
    {
        var session = month.Sessions[item.Session];
        var source = BulkCatalog.Sources.Values[item.Source];
        var path = BulkPages.PathOf(item.Page);
        row.Row().Id(item.Id);
        WriteSite(row, session);
        row.Id(session.Id).Id(month.Visits[item.Visit].Id).Moment(item.At)
            .Small((short)(item.IsCustom ? EventKind.Custom : EventKind.View)).Small((short)source.Channel)
            .Text(item.IsCustom ? BulkCatalog.Actions.Values[item.Action].Name : null)
            .Text(path).Text(source.Query).Text(BulkPages.TitleOf(item.Page)).Text(plan.Sites[session.Site].Domain)
            .Text(source.Medium == "email" ? null : source.Domain).Text(source.Path)
            .Text(source.Medium is null ? null : source.Domain).Text(source.Medium).Text(source.Campaign).Text(source.ClickId);
        WriteVisitor(row, session);
    }

    private void WriteRevenue(BulkCopy row, BulkEvent item)
    {
        var action = BulkCatalog.Actions.Values[item.Action];
        WriteOwner(row, item, action).Text(action.TextValue).Number(PriceOf(item));
    }

    private BulkCopy WriteOwner(BulkCopy row, BulkEvent item, BulkAction action)
    {
        var session = month.Sessions[item.Session];
        row.Row().Id(item.Id);
        WriteSite(row, session);
        return row.Id(session.Id).Moment(item.At).Text(action.Name);
    }

    private void WriteSite(BulkCopy row, BulkSession session) =>
        row.Id(plan.Sites[session.Site].WorkspaceId).Id(plan.Sites[session.Site].Id);

    private static void WriteVisitor(BulkCopy row, BulkSession session)
    {
        var client = BulkCatalog.Clients.Values[session.Client];
        var place = BulkCatalog.Places.Values[session.Place];
        row.Text(client.Browser).Text(client.OperatingSystem).Text(client.Device).Text(client.Screens[session.Screen])
            .Text(place.Language).Text(place.Country).Text(place.Region).Text(place.City);
    }
}
