using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Recording;
using Visibeam.Analytics.Sessions;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Sessions;

public sealed class SessionProfileLoader(ReportRunner runner)
{
    public const int EventsPerPage = 100;
    public const int MostLinked = 20;
    public const int MostReplays = 20;

    public async Task<SessionProfileData> LoadAsync(ReportRequest request, Guid sessionId, CancellationToken cancellationToken)
    {
        var (context, siteId) = (request.Context, request.Context.Site.Id);
        var lookup = await runner.TryAsync(
            context, async session => new SessionLookup(await SessionProfileQuery.RunAsync(session, siteId, sessionId, cancellationToken)), cancellationToken);
        if (lookup is { Profile: null })
        {
            return new() { IsMissing = true };
        }

        var page = new SessionsChoices(request.Address).Page;
        var events = runner.TryAsync(
            context, session => SessionEventsQuery.RunAsync(session, siteId, sessionId, new PageRequest(page, EventsPerPage), cancellationToken), cancellationToken);
        var properties = runner.TryAsync(
            context, session => SessionPropertiesQuery.RunAsync(session, siteId, sessionId, cancellationToken), cancellationToken);
        var linked = runner.TryAsync(
            context, session => LinkedSessionsQuery.RunAsync(session, siteId, sessionId, MostLinked, cancellationToken), cancellationToken);
        var replays = runner.TryAsync(
            context, session => SessionRecordingsQuery.RunAsync(session, siteId, sessionId, MostReplays, cancellationToken), cancellationToken);
        return new()
        {
            Profile = lookup?.Profile,
            Events = await events,
            Page = page,
            HasOlder = lookup?.Profile is { } profile && profile.Views + profile.Events > page * (long)EventsPerPage,
            Properties = await properties,
            Linked = await linked,
            Replays = await replays,
        };
    }
}
