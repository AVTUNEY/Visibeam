import type { Send } from '../connection.ts';
import type { Note, NoteDraft, NoteList } from './models.ts';
import type { NotesQuery } from './queries.ts';

export const notes = (send: Send) => ({
  listNotes: (siteId: string, query: NotesQuery = {}): Promise<NoteList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/notes`, { query }),
  createNote: (siteId: string, draft: NoteDraft): Promise<Note> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/notes`, { body: draft }),
  changeNote: (siteId: string, noteId: string, draft: NoteDraft): Promise<Note> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/notes/${encodeURIComponent(noteId)}`, { body: draft }),
  deleteNote: (siteId: string, noteId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/notes/${encodeURIComponent(noteId)}`),
});
