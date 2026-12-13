using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sharing;
using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.Shares;

public sealed record SharedView
{
    internal SharedView(Share share)
    {
        Id = share.Id;
        Revision = share.Revision;
        Kind = share.Kind;
        Token = share.Slug;
        SiteId = share.SiteId;
        BoardId = share.BoardId;
        Sections = [.. share.Sections.Select(static name => Enum.TryParse<ShareSection>(name, out var section) ? section : (ShareSection?)null).OfType<ShareSection>()];
        Properties = share.Properties;
        AllowsFilters = share.AllowsFilters;
        ShowsNotes = share.ShowsNotes;
        Range = RangeSelection.Parse(share.Range);
        TimeZone = share.TimeZone;
    }

    public Guid Id { get; }

    public int Revision { get; }

    public SharedKind Kind { get; }

    public string Token { get; }

    public Guid? SiteId { get; }

    public Guid? BoardId { get; }

    public IReadOnlyList<ShareSection> Sections { get; }

    public IReadOnlyList<string> Properties { get; }

    public bool AllowsFilters { get; }

    public bool ShowsNotes { get; }

    public RangeSelection? Range { get; }

    public string TimeZone { get; }
}
