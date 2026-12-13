using Visibeam.Components.Controls;

namespace Visibeam.Web.Features.Boards;

internal sealed record PartReadout(string Label, string Value, string Change = "", bool Rose = false, string? Before = null)
{
    public string? Note { get; init; }

    public IconName? NoteIcon { get; init; }
}
