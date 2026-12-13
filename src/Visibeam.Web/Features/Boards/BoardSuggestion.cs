using Visibeam.Domain.Boards;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Web.Features.Sites;

namespace Visibeam.Web.Features.Boards;

public sealed class BoardSuggestion(PartOptionsLoader options, SiteTrends trends)
{
    private const int MostOthers = 4;

    public async Task<BoardLayout> MakeAsync(WorkspaceAccess access, string zoneId, CancellationToken cancellationToken)
    {
        var places = await options.PlacesAsync(access, cancellationToken);
        var visitors = await trends.LoadAsync(access, places, zoneId, cancellationToken) ?? [];
        return Of([.. places.OrderBy(static place => place.Kind != SiteKind.Website).ThenByDescending(place => visitors.GetValueOrDefault(place.Id)?.Visitors ?? 0)]);
    }

    internal static BoardLayout Of(IReadOnlyList<Site> places)
    {
        if (places.Count == 0)
        {
            return BoardLayout.Empty;
        }

        var first = places[0];
        var left = first.Kind == SiteKind.Website ? FilterField.Path : FilterField.Country;
        var shown = places.Skip(1).Take(MostOthers).ToArray();
        return new()
        {
            Parts =
            [
                PartDefaults.Of(BoardPartKind.Figures, first),
                PartDefaults.Of(BoardPartKind.Chart, first),
                PartDefaults.Of(BoardPartKind.Now, first),
                PartDefaults.Of(BoardPartKind.List, first) with { Field = left },
                PartDefaults.Of(BoardPartKind.List, first) with { Field = FilterField.Channel },
                .. shown.Select((place, index) => PartDefaults.Of(BoardPartKind.Chart, place) with
                {
                    Title = place.Name,
                    Width = index == shown.Length - 1 && shown.Length % 2 == 1 ? BoardWidth.Full : BoardWidth.Half,
                }),
            ],
        };
    }
}
