using Visibeam.Domain.Boards;
using Visibeam.Domain.Events;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Api.Contracts;

internal sealed record BoardItem
{
    public Guid? Id { get; init; }

    public required BoardPartKind Kind { get; init; }

    public Guid? SiteId { get; init; }

    public string? Title { get; init; }

    public BoardWidth? Width { get; init; }

    public BoardHeight? Height { get; init; }

    public BoardFigure? Figure { get; init; }

    public FilterField? Field { get; init; }

    public Guid? ReportId { get; init; }

    public string? Event { get; init; }

    public string? Property { get; init; }

    public PropertyKind? PropertyKind { get; init; }

    public WebVital? Vital { get; init; }

    public string? Currency { get; init; }

    public string? Words { get; init; }

    public static BoardItem Of(BoardPart part) => new()
    {
        Id = part.Id,
        Kind = part.Kind,
        SiteId = part.SiteId,
        Title = part.Title,
        Width = part.Width,
        Height = part.Height,
        Figure = part.Figure,
        Field = part.Field,
        ReportId = part.ReportId,
        Event = part.Event,
        Property = part.Property,
        PropertyKind = part.PropertyKind,
        Vital = part.Vital,
        Currency = part.Currency,
        Words = part.Words,
    };

    public BoardPart ToPart() => new(Id ?? Guid.CreateVersion7(), Kind)
    {
        SiteId = SiteId,
        Title = Title ?? "",
        Width = Width ?? BoardWidth.Half,
        Height = Height ?? BoardHeight.Medium,
        Figure = Figure ?? BoardFigure.Visitors,
        Field = Field,
        ReportId = ReportId,
        Event = Event,
        Property = Property,
        PropertyKind = PropertyKind,
        Vital = Vital,
        Currency = Currency,
        Words = Words,
    };
}
