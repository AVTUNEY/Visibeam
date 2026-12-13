namespace Visibeam.Client;

public sealed record NoteList
{
    public required IReadOnlyList<Note> Items { get; init; }
}
