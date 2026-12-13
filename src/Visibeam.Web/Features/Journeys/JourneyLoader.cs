using Visibeam.Analytics.Journeys;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Journeys;

public sealed class JourneyLoader(ReportRunner runner)
{
    public async Task<JourneyData> LoadAsync(ReportRequest request, CancellationToken cancellationToken) => new(
        await runner.TryAsync(
            request.Context, session => JourneyQuery.RunAsync(session, request.Scope, new JourneyChoices(request.Address).Request, cancellationToken), cancellationToken));
}
