import type { Send } from '../connection.ts';
import type { ConversionSeries, Funnel, FunnelComparison, FunnelDraft, FunnelList, FunnelValueReport } from './models.ts';
import type { FunnelSeriesQuery, FunnelValuesQuery, ReportQuery } from './queries.ts';

export const funnels = (send: Send) => ({
  listFunnels: (siteId: string): Promise<FunnelList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/funnels`),
  createFunnel: (siteId: string, draft: FunnelDraft): Promise<Funnel> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/funnels`, { body: draft }),
  getFunnel: (siteId: string, funnelId: string): Promise<Funnel> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/funnels/${encodeURIComponent(funnelId)}`),
  changeFunnel: (siteId: string, funnelId: string, draft: FunnelDraft): Promise<Funnel> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/funnels/${encodeURIComponent(funnelId)}`, { body: draft }),
  deleteFunnel: (siteId: string, funnelId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/funnels/${encodeURIComponent(funnelId)}`),
  getFunnelNumbers: (siteId: string, funnelId: string, query: ReportQuery = {}): Promise<FunnelComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/funnels/${encodeURIComponent(funnelId)}/numbers`, { query }),
  getFunnelSeries: (siteId: string, funnelId: string, query: FunnelSeriesQuery = {}): Promise<ConversionSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/funnels/${encodeURIComponent(funnelId)}/series`, { query }),
  getFunnelValues: (siteId: string, funnelId: string, query: FunnelValuesQuery = {}): Promise<FunnelValueReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/funnels/${encodeURIComponent(funnelId)}/values`, { query }),
});
