import type { Send } from '../connection.ts';
import type { LinkDraft, PixelDraft, TrackedSite, TrackedSiteList } from './models.ts';

export const linksPixels = (send: Send) => ({
  listLinks: (workspaceId: string): Promise<TrackedSiteList> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/links`),
  createLink: (workspaceId: string, draft: LinkDraft): Promise<TrackedSite> =>
    send('POST', `workspaces/${encodeURIComponent(workspaceId)}/links`, { body: draft }),
  listPixels: (workspaceId: string): Promise<TrackedSiteList> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/pixels`),
  createPixel: (workspaceId: string, draft: PixelDraft): Promise<TrackedSite> =>
    send('POST', `workspaces/${encodeURIComponent(workspaceId)}/pixels`, { body: draft }),
  changeLink: (siteId: string, draft: LinkDraft): Promise<TrackedSite> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/link`, { body: draft }),
  changePixel: (siteId: string, draft: PixelDraft): Promise<TrackedSite> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/pixel`, { body: draft }),
});
