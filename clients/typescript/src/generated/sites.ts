import type { Send } from '../connection.ts';
import type { NameConfirmation, SiteActivity, SiteDraft, SiteVisitorsList, TrackedSite, TrackedSiteList } from './models.ts';
import type { DeleteSiteQuery, SiteVisitorsQuery } from './queries.ts';

export const sites = (send: Send) => ({
  listSites: (workspaceId: string): Promise<TrackedSiteList> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/sites`),
  createSite: (workspaceId: string, draft: SiteDraft): Promise<TrackedSite> =>
    send('POST', `workspaces/${encodeURIComponent(workspaceId)}/sites`, { body: draft }),
  getSiteVisitors: (workspaceId: string, query: SiteVisitorsQuery = {}): Promise<SiteVisitorsList> =>
    send('GET', `workspaces/${encodeURIComponent(workspaceId)}/sites/visitors`, { query }),
  getSite: (siteId: string): Promise<TrackedSite> =>
    send('GET', `sites/${encodeURIComponent(siteId)}`),
  changeSite: (siteId: string, draft: SiteDraft): Promise<TrackedSite> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}`, { body: draft }),
  deleteSite: (siteId: string, query: DeleteSiteQuery): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}`, { query }),
  resetSite: (siteId: string, draft: NameConfirmation): Promise<void> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/reset`, { body: draft }),
  getActivity: (siteId: string): Promise<SiteActivity> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/activity`),
});
