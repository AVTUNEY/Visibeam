using System.Net.Http.Json;

namespace Visibeam.Client;

public sealed class NotesApi
{
    private readonly ApiConnection _connection;

    internal NotesApi(ApiConnection connection) => _connection = connection;

    public Task<NoteList> ListNotesAsync(
        Guid siteId, NotesQuery? query = null, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Get, $"sites/{siteId}/notes", null, query, ApiJsonContext.Default.NoteList, cancellationToken);

    public Task<Note> CreateNoteAsync(
        Guid siteId, NoteDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Post, $"sites/{siteId}/notes", JsonContent.Create(draft, ApiJsonContext.Default.NoteDraft), null, ApiJsonContext.Default.Note, cancellationToken);

    public Task<Note> ChangeNoteAsync(
        Guid siteId, Guid noteId, NoteDraft draft, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Put, $"sites/{siteId}/notes/{noteId}", JsonContent.Create(draft, ApiJsonContext.Default.NoteDraft), null, ApiJsonContext.Default.Note, cancellationToken);

    public Task DeleteNoteAsync(
        Guid siteId, Guid noteId, CancellationToken cancellationToken = default) =>
        _connection.SendAsync(HttpMethod.Delete, $"sites/{siteId}/notes/{noteId}", null, null, cancellationToken);
}
