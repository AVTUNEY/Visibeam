using System.Text.Json.Serialization;
using Visibeam.Domain.Events;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;

namespace Visibeam.Domain.Boards;

public sealed record BoardPart(Guid Id, [property: JsonConverter(typeof(JsonStringEnumConverter<BoardPartKind>))] BoardPartKind Kind)
{
    public const int LongestTitle = 100;
    public const int LongestWords = 4_000;

    public Guid? SiteId { get; init; }

    public string Title { get; init; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter<BoardWidth>))]
    public BoardWidth Width { get; init; } = BoardWidth.Half;

    [JsonConverter(typeof(JsonStringEnumConverter<BoardHeight>))]
    public BoardHeight Height { get; init; } = BoardHeight.Medium;

    [JsonConverter(typeof(JsonStringEnumConverter<BoardFigure>))]
    public BoardFigure Figure { get; init; } = BoardFigure.Visitors;

    [JsonConverter(typeof(JsonStringEnumConverter<FilterField>))]
    public FilterField? Field { get; init; }

    public Guid? ReportId { get; init; }

    public string? Event { get; init; }

    public string? Property { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter<PropertyKind>))]
    public PropertyKind? PropertyKind { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter<WebVital>))]
    public WebVital? Vital { get; init; }

    public string? Currency { get; init; }

    public string? Words { get; init; }

    public bool ShowsSameAs(BoardPart other) => this with { Title = other.Title, Width = other.Width } == other;
}
