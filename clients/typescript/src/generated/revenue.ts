import type { Send } from '../connection.ts';
import type { BuyerPage, RevenueAnswer, RevenueEventReport, RevenueSeries, RevenueValueReport } from './models.ts';
import type { BuyersQuery, RevenueEventsQuery, RevenueQuery, RevenueSeriesQuery, RevenueValuesQuery } from './queries.ts';

export const revenue = (send: Send) => ({
  getRevenue: (siteId: string, query: RevenueQuery = {}): Promise<RevenueAnswer> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/revenue`, { query }),
  getRevenueSeries: (siteId: string, query: RevenueSeriesQuery = {}): Promise<RevenueSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/revenue/series`, { query }),
  getRevenueEvents: (siteId: string, query: RevenueEventsQuery = {}): Promise<RevenueEventReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/revenue/events`, { query }),
  getRevenueValues: (siteId: string, query: RevenueValuesQuery = {}): Promise<RevenueValueReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/revenue/values`, { query }),
  getBuyers: (siteId: string, query: BuyersQuery = {}): Promise<BuyerPage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/revenue/buyers`, { query }),
});
