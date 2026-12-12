using Visibeam.Domain.Audiences;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Audiences;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Audiences;

public sealed class AudienceServiceTests(TestDatabase database)
{
    private readonly AudienceService _audiences = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static AudienceDefinition Georgians => AudienceDefinition.From(new()
    {
        Fields = [new(FilterField.Country, FilterOperator.Is, ["GE"])],
        Properties = [new(PropertyOwner.Session, "plan", PropertyKind.Text, PropertyOperator.Is, "pro")],
        MatchAny = true,
    });

    [Fact]
    public async Task Segment_IsSavedChangedAndDeleted()
    {
        var tenant = await database.CreateTenantAsync();

        var created = await SaveAsync(tenant, null, AudienceKind.Segment, " Georgians ", Georgians);
        var renamed = await SaveAsync(tenant, created.Audience!.Id, AudienceKind.Segment, "From Georgia", Georgians);
        var stored = Assert.Single(await _audiences.ListAsync(tenant.Access, tenant.SiteId, Token));

        Assert.Equal(created.Audience.Id, renamed.Audience!.Id);
        Assert.Equal("From Georgia", stored.Name);
        Assert.Equivalent(Georgians.ToFilters(), stored.Definition.ToFilters(), strict: true);
        Assert.Equal(AudienceProblem.None, await _audiences.DeleteAsync(tenant.Access, tenant.SiteId, stored.Id, Token));
        Assert.Empty(await _audiences.ListAsync(tenant.Access, tenant.SiteId, Token));
    }

    [Fact]
    public async Task Incomplete_AudiencesAreRefused()
    {
        var tenant = await database.CreateTenantAsync();

        Assert.Equal(AudienceProblem.NameRequired, (await SaveAsync(tenant, null, AudienceKind.Segment, " ", Georgians)).Problem);
        Assert.Equal(AudienceProblem.FiltersRequired, (await SaveAsync(tenant, null, AudienceKind.Segment, "x", new())).Problem);
        Assert.Equal(AudienceProblem.ActionRequired, (await SaveAsync(tenant, null, AudienceKind.Cohort, "x", Georgians)).Problem);
    }

    [Fact]
    public async Task AnotherWorkspace_CanNeitherSeeNorChangeNorDelete()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var audience = (await SaveAsync(theirs, null, AudienceKind.Segment, "Secret", Georgians)).Audience!;

        Assert.Empty(await _audiences.ListAsync(mine.Access, theirs.SiteId, Token));
        Assert.Equal(AudienceProblem.NotFound, await _audiences.DeleteAsync(mine.Access, theirs.SiteId, audience.Id, Token));
        Assert.Equal(AudienceProblem.NotFound, (await _audiences.SaveAsync(mine.Access, theirs.SiteId, audience.Id, AudienceKind.Segment, "x", Georgians, Token)).Problem);
        Assert.Equal(AudienceProblem.NotFound, (await _audiences.SaveAsync(mine.Access, theirs.SiteId, null, AudienceKind.Segment, "x", Georgians, Token)).Problem);
        Assert.Single(await _audiences.ListAsync(theirs.Access, theirs.SiteId, Token));
    }

    private Task<AudienceChange> SaveAsync(TestTenant tenant, Guid? id, AudienceKind kind, string name, AudienceDefinition definition) =>
        _audiences.SaveAsync(tenant.Access, tenant.SiteId, id, kind, name, definition, Token);
}
