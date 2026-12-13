import type { Send } from '../connection.ts';
import type { Attribution, ChangeExplanation, ChangedValuePage, HeadlineComparison, Journeys, NamedValueList, Realtime, RetentionReport, TrafficSeries, ValuePage, WeeklyVisitorsReport } from './models.ts';
import type { AttributionQuery, BreakdownQuery, CampaignsQuery, ComparisonQuery, ExplanationQuery, JourneysQuery, ListQuery, ReportQuery, TrafficSeriesQuery, ValuesQuery } from './queries.ts';

export const reports = (send: Send) => ({
  getOverview: (siteId: string, query: ReportQuery = {}): Promise<HeadlineComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/overview`, { query }),
  getTrafficSeries: (siteId: string, query: TrafficSeriesQuery = {}): Promise<TrafficSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/series`, { query }),
  getWeeklyVisitors: (siteId: string, query: ReportQuery = {}): Promise<WeeklyVisitorsReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/weekly`, { query }),
  getRetention: (siteId: string, query: ReportQuery = {}): Promise<RetentionReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/retention`, { query }),
  getExplanation: (siteId: string, query: ExplanationQuery = {}): Promise<ChangeExplanation> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/explanation`, { query }),
  getBreakdown: (siteId: string, query: BreakdownQuery = {}): Promise<ValuePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/breakdown`, { query }),
  getCampaigns: (siteId: string, query: CampaignsQuery = {}): Promise<ValuePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/campaigns`, { query }),
  getComparison: (siteId: string, query: ComparisonQuery = {}): Promise<ChangedValuePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/comparison`, { query }),
  getJourneys: (siteId: string, query: JourneysQuery = {}): Promise<Journeys> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/journeys`, { query }),
  getAttribution: (siteId: string, query: AttributionQuery = {}): Promise<Attribution> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/attribution`, { query }),
  getRealtime: (siteId: string, query: ReportQuery = {}): Promise<Realtime> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/realtime`, { query }),
  getList: (siteId: string, kind: 'pages' | 'entrypages' | 'exitpages' | 'titles' | 'referrers' | 'channels' | 'browsers' | 'operatingsystems' | 'devices' | 'screens' | 'languages' | 'countries' | 'regions' | 'cities' | 'hostnames' | 'tags' | 'queries' | 'referrerbrands' | 'fullpages', query: ListQuery = {}): Promise<ValuePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/lists/${encodeURIComponent(kind)}`, { query }),
  findValues: (siteId: string, query: ValuesQuery = {}): Promise<NamedValueList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/values`, { query }),
});
