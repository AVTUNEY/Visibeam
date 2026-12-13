import type { Send } from '../connection.ts';
import type { BoardDetails, BoardEdit, BoardList, CopyName, DashboardEdit, NewBoard } from './models.ts';

export const boards = (send: Send) => ({
  listBoards: (workspaceId: string): Promise<BoardList> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/boards`),
  createBoard: (workspaceId: string, draft: NewBoard): Promise<BoardDetails> =>
    send('POST', `workspaces/${encodeURIComponent(workspaceId)}/boards`, { body: draft }),
  getBoard: (workspaceId: string, boardId: string): Promise<BoardDetails> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}`),
  changeBoard: (workspaceId: string, boardId: string, draft: BoardEdit): Promise<BoardDetails> =>
    send('PUT', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}`, { body: draft }),
  deleteBoard: (workspaceId: string, boardId: string): Promise<void> =>
    send('DELETE', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}`),
  copyBoard: (workspaceId: string, boardId: string, draft: CopyName): Promise<BoardDetails> =>
    send('POST', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}/copy`, { body: draft }),
  getDashboard: (workspaceId: string): Promise<BoardDetails> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/dashboard`),
  changeDashboard: (workspaceId: string, draft: DashboardEdit): Promise<BoardDetails> =>
    send('PUT', `workspaces/${encodeURIComponent(workspaceId)}/dashboard`, { body: draft }),
});
