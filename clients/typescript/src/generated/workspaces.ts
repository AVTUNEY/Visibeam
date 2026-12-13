import type { Send } from '../connection.ts';
import type { KeyDetails, WorkspaceDetails, WorkspaceList } from './models.ts';

export const workspaces = (send: Send) => ({
  getMe: (): Promise<KeyDetails> =>
    send('GET', `me`),
  listWorkspaces: (): Promise<WorkspaceList> =>
    send('GET', `workspaces`),
  getWorkspace: (workspaceId: string): Promise<WorkspaceDetails> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}`),
});
