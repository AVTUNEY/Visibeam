using Visibeam.Domain.Reporting;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Annotations;

public sealed class AnnotationServiceTests(TestDatabase database)
{
    private static readonly TimeZoneInfo _tbilisi = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tbilisi");
    private static readonly TimeZoneInfo _newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    private static readonly DateOnly _day = new(2026, 3, 10);

    private readonly AnnotationService _notes = new(database.Sessions, TimeProvider.System);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AllDayNote_StaysOnItsDateInEveryZone()
    {
        var tenant = await database.CreateTenantAsync();
        await SaveAsync(tenant, null, new(_day, null, " Launch "));

        foreach (var zone in new[] { _tbilisi, _newYork, TimeZoneInfo.Utc })
        {
            var note = Assert.Single(await OnAsync(tenant, _day, zone));
            Assert.Equal("Launch", note.Note);
            Assert.Equal(_day, AnnotationMoment.Day(note, zone));
            Assert.Equal(RangeSelection.StartOfDay(_day, zone), AnnotationMoment.Of(note, zone));
            Assert.Empty(await OnAsync(tenant, _day.AddDays(-1), zone));
            Assert.Empty(await OnAsync(tenant, _day.AddDays(1), zone));
        }
    }

    [Fact]
    public async Task TimedNote_IsAMomentAndCanBeChangedAndDeleted()
    {
        var tenant = await database.CreateTenantAsync();
        await SaveAsync(tenant, null, new(_day, new(1, 30), "Deploy"));
        var note = Assert.Single(await OnAsync(tenant, _day, _tbilisi));

        Assert.Equal(new DateTimeOffset(2026, 3, 9, 21, 30, 0, TimeSpan.Zero), note.OccurredAt);
        Assert.Equal(tenant.PersonId, note.PersonId);
        Assert.Single(await OnAsync(tenant, _day.AddDays(-1), _newYork));
        Assert.Equal(AnnotationProblem.None, await SaveAsync(tenant, note.Id, new(_day, null, "Rollback")));
        Assert.Equal(("Rollback", true), (await OnAsync(tenant, _day, _tbilisi)).Select(static item => (item.Note, item.IsAllDay)).Single());
        Assert.Equal(AnnotationProblem.None, await _notes.DeleteAsync(tenant.Access, tenant.SiteId, note.Id, Token));
        Assert.Empty(await OnAsync(tenant, _day, _tbilisi));
    }

    [Fact]
    public async Task Notes_NeedTextARoleAndTheWorkspace()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await SaveAsync(theirs, null, new(_day, null, "Secret"));
        var secret = Assert.Single(await OnAsync(theirs, _day, _tbilisi));
        var viewer = new WorkspaceAccess(theirs.Access.WorkspaceId, "", "", WorkspaceRole.Viewer);

        Assert.Equal(AnnotationProblem.NoteRequired, await SaveAsync(mine, null, new(_day, null, "  ")));
        Assert.Equal(AnnotationProblem.NoteRequired, await SaveAsync(mine, null, new(_day, null, new('x', AnnotationService.LongestNote + 1))));
        Assert.Empty(await _notes.ListAsync(mine.Access, theirs.SiteId, RangeOf(_day, _tbilisi), _tbilisi, Token));
        foreach (var (access, expected) in new[] { (mine.Access, AnnotationProblem.NotFound), (viewer, AnnotationProblem.NotAllowed) })
        {
            Assert.Equal(expected, await _notes.SaveAsync(access, theirs.SiteId, null, mine.PersonId, new(_day, null, "x"), _tbilisi, Token));
            Assert.Equal(expected, await _notes.SaveAsync(access, theirs.SiteId, secret.Id, mine.PersonId, new(_day, null, "x"), _tbilisi, Token));
            Assert.Equal(expected, await _notes.DeleteAsync(access, theirs.SiteId, secret.Id, Token));
        }

        Assert.Equal("Secret", Assert.Single(await OnAsync(theirs, _day, _tbilisi)).Note);
    }

    private static DateRange RangeOf(DateOnly day, TimeZoneInfo zone) => new(RangeSelection.StartOfDay(day, zone), RangeSelection.StartOfDay(day.AddDays(1), zone));

    private Task<IReadOnlyList<Annotation>> OnAsync(TestTenant tenant, DateOnly day, TimeZoneInfo zone) =>
        _notes.ListAsync(tenant.Access, tenant.SiteId, RangeOf(day, zone), zone, Token);

    private Task<AnnotationProblem> SaveAsync(TestTenant tenant, Guid? id, AnnotationDraft draft) =>
        _notes.SaveAsync(tenant.Access, tenant.SiteId, id, tenant.PersonId, draft, _tbilisi, Token);
}
