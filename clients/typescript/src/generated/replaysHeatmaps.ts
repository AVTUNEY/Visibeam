import type { Send } from '../connection.ts';
import type { ClickHeatmap, HeatPagePage, ReplayPage, ScrollHeatmap } from './models.ts';
import type { ClickHeatmapQuery, HeatmapPagesQuery, ReplaysQuery, ScrollHeatmapQuery } from './queries.ts';

export const replaysHeatmaps = (send: Send) => ({
  listReplays: (siteId: string, query: ReplaysQuery = {}): Promise<ReplayPage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/replays`, { query }),
  listHeatmapPages: (siteId: string, query: HeatmapPagesQuery = {}): Promise<HeatPagePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/heatmaps`, { query }),
  getClickHeatmap: (siteId: string, query: ClickHeatmapQuery = {}): Promise<ClickHeatmap> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/heatmaps/clicks`, { query }),
  getScrollHeatmap: (siteId: string, query: ScrollHeatmapQuery = {}): Promise<ScrollHeatmap> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/heatmaps/scroll`, { query }),
});
