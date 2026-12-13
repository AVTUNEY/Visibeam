import type { Send } from '../connection.ts';
import type { ShareLink, ShareLinkDraft, ShareLinkList, SwitchState } from './models.ts';

export const shares = (send: Send) => ({
  listBoardShares: (workspaceId: string, boardId: string): Promise<ShareLinkList> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}/shares`),
  createBoardShare: (workspaceId: string, boardId: string, draft: ShareLinkDraft): Promise<ShareLink> =>
    send('POST', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}/shares`, { body: draft }),
  changeBoardShare: (workspaceId: string, boardId: string, shareId: string, draft: ShareLinkDraft): Promise<ShareLink> =>
    send('PUT', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}/shares/${encodeURIComponent(shareId)}`, { body: draft }),
  deleteBoardShare: (workspaceId: string, boardId: string, shareId: string): Promise<void> =>
    send('DELETE', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}/shares/${encodeURIComponent(shareId)}`),
  switchBoardShare: (workspaceId: string, boardId: string, shareId: string, draft: SwitchState): Promise<ShareLink> =>
    send('PUT', `workspaces/${encodeURIComponent(workspaceId)}/boards/${encodeURIComponent(boardId)}/shares/${encodeURIComponent(shareId)}/switch`, { body: draft }),
  listSiteShares: (siteId: string): Promise<ShareLinkList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/shares`),
  createSiteShare: (siteId: string, draft: ShareLinkDraft): Promise<ShareLink> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/shares`, { body: draft }),
  changeSiteShare: (siteId: string, shareId: string, draft: ShareLinkDraft): Promise<ShareLink> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/shares/${encodeURIComponent(shareId)}`, { body: draft }),
  deleteSiteShare: (siteId: string, shareId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/shares/${encodeURIComponent(shareId)}`),
  switchSiteShare: (siteId: string, shareId: string, draft: SwitchState): Promise<ShareLink> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/shares/${encodeURIComponent(shareId)}/switch`, { body: draft }),
});
