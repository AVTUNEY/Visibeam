using System.Globalization;
using Visibeam.Analytics.Journeys;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Journeys;

public sealed class JourneyChoices(ReportAddress address)
{
    private const string StepsKey = "steps";
    private const string StartKey = "start";
    private const string EndKey = "end";
    private const string FollowKey = "follow";
    private const string ViewKey = "view";
    private const int StandardSteps = 4;
    private const char PositionSeparator = '.';
    private const char PathStart = '/';

    private static readonly IReadOnlyList<JourneyView> _views = Enum.GetValues<JourneyView>();

    public static IEnumerable<int> StepCounts { get; } = Enumerable.Range(JourneyRequest.FewestSteps, JourneyRequest.MostSteps - JourneyRequest.FewestSteps + 1);

    public static IReadOnlyList<JourneyView> Views => _views;

    public int Steps => int.TryParse(address.Choice(StepsKey), NumberStyles.None, CultureInfo.InvariantCulture, out var steps)
        && steps is >= JourneyRequest.FewestSteps and <= JourneyRequest.MostSteps ? steps : StandardSteps;

    public string Start => address.Choice(StartKey) ?? "";

    public string End => address.Choice(EndKey) ?? "";

    public JourneyView View => address.Choice(ViewKey, _views);

    public JourneyPlace? Followed
    {
        get
        {
            var parts = address.Choice(FollowKey)?.Split(PositionSeparator, 2);
            return parts is [var position, var code] && int.TryParse(position, NumberStyles.None, CultureInfo.InvariantCulture, out var place)
                && place >= 1 && place <= Steps && JourneyStep.Parse(code) is { } step ? new(place, step) : null;
        }
    }

    public JourneyRequest Request => new(Steps, Step(Start), Step(End), Followed);

    public string Of(int steps) =>
        address.Choose(FollowKey, null).Choose(StepsKey, steps == StandardSteps ? null : steps.ToString(CultureInfo.InvariantCulture)).Url;

    public string Of(JourneyView view) => address.Choose(ViewKey, view, _views).Url;

    public string Between(string start, string end) => address.Choose(FollowKey, null).Choose(StartKey, start.Trim()).Choose(EndKey, end.Trim()).Url;

    public string Follow(JourneyPlace? place) =>
        address.Choose(FollowKey, place?.Step is { } step ? string.Create(CultureInfo.InvariantCulture, $"{place.Position}{PositionSeparator}{step.Code}") : null).Url;

    private static JourneyStep? Step(string name) => name.Length == 0 ? null : new(name[0] != PathStart, name);
}
