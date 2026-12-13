import type { Send } from '../connection.ts';
import type { VitalListComparison, VitalSeries, VitalValueReport } from './models.ts';
import type { ReportQuery, VitalSeriesQuery, VitalValuesQuery } from './queries.ts';

export const vitals = (send: Send) => ({
  getVitals: (siteId: string, query: ReportQuery = {}): Promise<VitalListComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/vitals`, { query }),
  getVitalSeries: (siteId: string, query: VitalSeriesQuery = {}): Promise<VitalSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/vitals/series`, { query }),
  getVitalValues: (siteId: string, query: VitalValuesQuery = {}): Promise<VitalValueReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/vitals/values`, { query }),
});
