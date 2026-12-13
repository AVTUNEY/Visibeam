using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Journeys;
using Visibeam.Components.Charts;
using Visibeam.Components.Formatting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Journeys;

internal sealed class JourneyPresenter
{
    private readonly JourneyResult _result;
    private readonly JourneyChoices _choices;
    private readonly ReportFormat _format;
    private readonly IStringLocalizer<Text> _text;
    private readonly JourneyNode[][] _columns;

    public JourneyPresenter(JourneyResult result, JourneyChoices choices, ReportFormat format, IStringLocalizer<Text> text)
    {
        (_result, _choices, _format, _text) = (result, choices, format, text);
        _columns =
        [
            .. result.Nodes.GroupBy(static node => node.Place.Position).OrderBy(static column => column.Key)
                .Select(static column => column.OrderBy(static node => node.Place.Step is null).ToArray()),
        ];
    }

    public IReadOnlyList<JourneyColumn> Columns() => [.. _columns.Select((nodes, index) =>
    {
        var visits = nodes.Sum(static node => node.Visits);
        var ended = index == 0 ? 0 : _columns[index - 1].Sum(static node => node.Visits) - visits;
        return new JourneyColumn(
            _text["StepNumber", index + 1],
            _text["JourneyVisitCount", _format.Number(visits)],
            ended == 0 ? null : _text["JourneyEnded", _format.Number(ended)].Value,
            [.. nodes.Select(Block)]);
    })];

    public IReadOnlyList<JourneyThread> Threads() =>
        [.. _result.Links.Select(link => new JourneyThread(link.From.Position - 1, Row(link.From), Row(link.To), Share(link.Visits)))];

    public double Share(long visits) => _result.Visits == 0 ? 0 : (double)visits / _result.Visits;

    private JourneyBlock Block(JourneyNode node)
    {
        var visits = _format.Number(node.Visits);
        if (node.Place.Step is not { } step)
        {
            return new(_text["JourneyOther"], visits, Share(node.Visits));
        }

        var isCurrent = node.Place == _choices.Followed;
        return new(step.Name, visits, Share(node.Visits), _choices.Follow(isCurrent ? null : node.Place))
        {
            IsEvent = step.IsEvent,
            IsCurrent = isCurrent,
            Description = _text[isCurrent ? "JourneyFollowed" : "JourneyFollow", step.Name, node.Place.Position, visits],
        };
    }

    private int Row(JourneyPlace place) => Array.FindIndex(_columns[place.Position - 1], node => node.Place == place);
}
