using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.SavedReports;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.SavedReports;

public sealed class SavedReportServiceTests(TestDatabase database)
{
    private static readonly SavedReportDefinition _goal = SavedReportDefinition.Goal(new(CohortActionKind.Page, "/thanks/*"));
    private static readonly SavedReportDefinition _funnel = SavedReportDefinition.Funnel(
        [
            new(CohortActionKind.Page, "/"),
            new(CohortActionKind.Event, "buy")
            {
                Properties = [PropertyFilterCode.Format(new(PropertyOwner.Event, "price", PropertyKind.Number, PropertyOperator.Above, "50"))],
            },
        ],
        60,
        isStrict: true);

    private readonly SavedReportService _reports = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Funnel_IsSavedChangedAndDeleted()
    {
        var tenant = await database.CreateTenantAsync();

        var created = await SaveAsync(tenant.Access, tenant.SiteId, null, SavedReportKind.Funnel, " Purchase ", _funnel);
        var renamed = await SaveAsync(tenant.Access, tenant.SiteId, created.Report!.Id, SavedReportKind.Funnel, "Buying", _funnel);
        var stored = Assert.Single(await _reports.ListAsync(tenant.Access, tenant.SiteId, SavedReportKind.Funnel, Token));

        Assert.Equal((created.Report.Id, "Buying"), (renamed.Report!.Id, stored.Name));
        Assert.Equivalent(_funnel, stored.Definition, strict: true);
        Assert.Equal("price", Assert.Single(stored.Definition.Steps[1].ToConditions()).Key);
        Assert.Empty(await _reports.ListAsync(tenant.Access, tenant.SiteId, SavedReportKind.Goal, Token));
        Assert.Equal(SavedReportProblem.NotFound, (await SaveAsync(tenant.Access, tenant.SiteId, stored.Id, SavedReportKind.Goal, "x", _goal)).Problem);
        Assert.Equal(SavedReportProblem.None, await _reports.DeleteAsync(tenant.Access, tenant.SiteId, stored.Id, Token));
        Assert.Empty(await _reports.ListAsync(tenant.Access, tenant.SiteId, SavedReportKind.Funnel, Token));
    }

    [Fact]
    public async Task Incomplete_ReportsAreRefused()
    {
        var tenant = await database.CreateTenantAsync();
        var nine = Enumerable.Repeat(new ReportStep(CohortActionKind.Page, "/"), 9).ToArray();

        foreach (var (kind, name, definition, problem) in new[]
        {
            (SavedReportKind.Goal, " ", _goal, SavedReportProblem.NameRequired),
            (SavedReportKind.Goal, new string('x', 101), _goal, SavedReportProblem.NameRequired),
            (SavedReportKind.Goal, "x", _funnel, SavedReportProblem.StepCount),
            (SavedReportKind.Goal, "x", SavedReportDefinition.Goal(new(CohortActionKind.Page, "thanks")), SavedReportProblem.StepIncomplete),
            (SavedReportKind.Goal, "x", SavedReportDefinition.Goal(new(CohortActionKind.Event, "")), SavedReportProblem.StepIncomplete),
            (SavedReportKind.Goal, "x", SavedReportDefinition.Goal(new(CohortActionKind.Event, "buy") { Properties = ["nonsense"] }), SavedReportProblem.StepIncomplete),
            (SavedReportKind.Funnel, "x", _goal, SavedReportProblem.StepCount),
            (SavedReportKind.Funnel, "x", SavedReportDefinition.Funnel(nine, 60), SavedReportProblem.StepCount),
            (SavedReportKind.Funnel, "x", _funnel with { WindowMinutes = 0 }, SavedReportProblem.WindowInvalid),
        })
        {
            Assert.Equal(problem, (await SaveAsync(tenant.Access, tenant.SiteId, null, kind, name, definition)).Problem);
        }
    }

    [Fact]
    public async Task Viewers_SeeButCannotChange()
    {
        var tenant = await database.CreateTenantAsync();
        var goal = (await SaveAsync(tenant.Access, tenant.SiteId, null, SavedReportKind.Goal, "Thanks", _goal)).Report!;
        await database.ExecuteAsync($"update memberships set role = 1 where person_id = '{tenant.PersonId}'");
        var viewer = (await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token))!;

        Assert.Single(await _reports.ListAsync(viewer, tenant.SiteId, SavedReportKind.Goal, Token));
        Assert.Equal(SavedReportProblem.NotAllowed, (await SaveAsync(viewer, tenant.SiteId, goal.Id, SavedReportKind.Goal, "x", _goal)).Problem);
        Assert.Equal(SavedReportProblem.NotAllowed, await _reports.DeleteAsync(viewer, tenant.SiteId, goal.Id, Token));
    }

    [Fact]
    public async Task AnotherWorkspace_CanNeitherSeeNorChangeNorDelete()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var goal = (await SaveAsync(theirs.Access, theirs.SiteId, null, SavedReportKind.Goal, "Secret", _goal)).Report!;

        Assert.Empty(await _reports.ListAsync(mine.Access, theirs.SiteId, SavedReportKind.Goal, Token));
        Assert.Equal(SavedReportProblem.NotFound, await _reports.DeleteAsync(mine.Access, theirs.SiteId, goal.Id, Token));
        Assert.Equal(SavedReportProblem.NotFound, (await SaveAsync(mine.Access, theirs.SiteId, goal.Id, SavedReportKind.Goal, "x", _goal)).Problem);
        Assert.Equal(SavedReportProblem.NotFound, (await SaveAsync(mine.Access, theirs.SiteId, null, SavedReportKind.Goal, "x", _goal)).Problem);
        Assert.Equal(SavedReportProblem.NotFound, (await SaveAsync(mine.Access, mine.SiteId, goal.Id, SavedReportKind.Goal, "x", _goal)).Problem);
        Assert.Equal("Secret", Assert.Single(await _reports.ListAsync(theirs.Access, theirs.SiteId, SavedReportKind.Goal, Token)).Name);
    }

    [Fact]
    public async Task TheSite_TakesItsReportsWithIt()
    {
        var tenant = await database.CreateTenantAsync();
        await SaveAsync(tenant.Access, tenant.SiteId, null, SavedReportKind.Goal, "Thanks", _goal);

        await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
        await using var command = session.Command($"delete from sites where id = '{tenant.SiteId}'");
        await command.ExecuteNonQueryAsync(Token);
        await session.CommitAsync(Token);

        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from saved_reports where site_id = '{tenant.SiteId}'"));
    }

    private Task<SavedReportChange> SaveAsync(WorkspaceAccess access, Guid siteId, Guid? id, SavedReportKind kind, string name, SavedReportDefinition definition) =>
        _reports.SaveAsync(access, siteId, id, kind, name, definition, Token);
}
