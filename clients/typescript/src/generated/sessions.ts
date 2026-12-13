import type { Send } from '../connection.ts';
import type { PropertyHolderPage, PropertyOverview, PropertySeries, PropertyValueCounts, SessionActivityEventList, SessionDetails, SessionPage, SessionTotalsComparison } from './models.ts';
import type { ReportQuery, SessionEventsQuery, SessionPropertyRowsQuery, SessionPropertySeriesQuery, SessionPropertyValuesQuery, SessionsQuery } from './queries.ts';

export const sessions = (send: Send) => ({
  getSessionTotals: (siteId: string, query: ReportQuery = {}): Promise<SessionTotalsComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/sessions/totals`, { query }),
  listSessions: (siteId: string, query: SessionsQuery = {}): Promise<SessionPage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/sessions`, { query }),
  getSessionProperties: (siteId: string, query: ReportQuery = {}): Promise<PropertyOverview> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/sessions/properties`, { query }),
  getSessionPropertyValues: (siteId: string, query: SessionPropertyValuesQuery = {}): Promise<PropertyValueCounts> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/sessions/properties/values`, { query }),
  getSessionPropertySeries: (siteId: string, query: SessionPropertySeriesQuery = {}): Promise<PropertySeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/sessions/properties/series`, { query }),
  getSessionPropertyRows: (siteId: string, query: SessionPropertyRowsQuery = {}): Promise<PropertyHolderPage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/sessions/properties/rows`, { query }),
  getSession: (siteId: string, sessionId: string): Promise<SessionDetails> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/sessions/${encodeURIComponent(sessionId)}`),
  getSessionEvents: (siteId: string, sessionId: string, query: SessionEventsQuery = {}): Promise<SessionActivityEventList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/sessions/${encodeURIComponent(sessionId)}/events`, { query }),
});
