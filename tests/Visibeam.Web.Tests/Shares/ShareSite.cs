using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Shares;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Web.Tests.Shares;

internal sealed class ShareSite(TestDatabase database, TestSite site)
{
    public const string Days = "range=2026-03-10..2026-03-10";
    public const string OtherSite = "Unreleased venture";
    public const string Person = "person-ada";
    public const string HiddenKey = "hidden-key";
    public const string HiddenValue = "hidden-value";
    public const string HiddenGoal = "Hidden goal";
    public const string Workspace = "Confidential";

    public static Guid Visitor { get; } = new("ad000000-0000-4000-8000-000000000001");

    public TestTenant Tenant => site.Tenant;

    public static async Task<ShareSite> CreateAsync(TestDatabase database)
    {
        var site = new TestSite(database, await database.CreateTenantAsync(Workspace));
        var buy = site.Events.Custom(2, "buy", Visitor) with
        {
            Properties = [new("plan", PropertyKind.Text, "gold"), new(HiddenKey, PropertyKind.Text, HiddenValue)],
            Revenue = new(40, "EUR"),
        };
        await site.StoreAsync(
            site.Events.View(0, Visitor, "/pricing", Person),
            buy,
            site.Events.Vitals(3, new(1200, 40, 0.1, 900, 200), Visitor, "/pricing"),
            site.Events.View(5, Guid.NewGuid(), "/about"),
            site.Events.View(7, Guid.NewGuid(), "/about"));
        await new TrackedAddressService(database.Sessions, TimeProvider.System).CreateAsync(
            site.Tenant.Access, new(SiteKind.Link, OtherSite, null, "unreleased.example"), CancellationToken.None);
        var result = new ShareSite(database, site);
        await result.SaveGoalAsync("Purchase", []);
        await result.SaveGoalAsync(HiddenGoal, [PropertyFilterCode.Format(new(PropertyOwner.Event, HiddenKey, PropertyKind.Text, PropertyOperator.Is, HiddenValue))]);
        return result;
    }

    public async Task<string> ShareAsync(ShareDraft? draft = null) =>
        Paths.Share((await new TestShares(database).CreateAsync(site.Tenant, draft ?? TestShares.Everything with { Properties = ["plan"] })).Slug);

    private Task<SavedReportChange> SaveGoalAsync(string name, string[] conditions) => new SavedReportService(database.Sessions, TimeProvider.System).SaveAsync(
        site.Tenant.Access,
        site.Tenant.SiteId,
        null,
        SavedReportKind.Goal,
        name,
        SavedReportDefinition.Goal(new(CohortActionKind.Event, "buy") { Properties = conditions }),
        CancellationToken.None);
}
