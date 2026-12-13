import type { Send } from '../connection.ts';
import type { EventLogPage, EventNameReport, EventSeries, EventTotalsComparison, PropertyHolderPage, PropertyOverview, PropertySeries, PropertyValueCounts } from './models.ts';
import type { EventLogQuery, EventNamesQuery, EventPropertiesQuery, EventPropertyRowsQuery, EventPropertySeriesQuery, EventPropertyValuesQuery, EventSeriesQuery, EventTotalsQuery } from './queries.ts';

export const events = (send: Send) => ({
  getEventTotals: (siteId: string, query: EventTotalsQuery = {}): Promise<EventTotalsComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events`, { query }),
  getEventSeries: (siteId: string, query: EventSeriesQuery = {}): Promise<EventSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/series`, { query }),
  getEventNames: (siteId: string, query: EventNamesQuery = {}): Promise<EventNameReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/names`, { query }),
  getEventLog: (siteId: string, query: EventLogQuery = {}): Promise<EventLogPage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/log`, { query }),
  getEventProperties: (siteId: string, query: EventPropertiesQuery = {}): Promise<PropertyOverview> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/properties`, { query }),
  getEventPropertyValues: (siteId: string, query: EventPropertyValuesQuery = {}): Promise<PropertyValueCounts> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/properties/values`, { query }),
  getEventPropertySeries: (siteId: string, query: EventPropertySeriesQuery = {}): Promise<PropertySeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/properties/series`, { query }),
  getEventPropertyRows: (siteId: string, query: EventPropertyRowsQuery = {}): Promise<PropertyHolderPage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/events/properties/rows`, { query }),
});
