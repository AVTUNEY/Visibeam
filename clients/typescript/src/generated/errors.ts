import type { Send } from '../connection.ts';
import type { ErrorSeries, ErrorTotalsComparison, ErrorValueReport, Issue, IssuePage, IssueStatusDraft, Occurrence, OccurrencePage } from './models.ts';
import type { ErrorSeriesQuery, ErrorTotalsQuery, ErrorValuesQuery, IssuesQuery, OccurrencesQuery, ReportQuery } from './queries.ts';

export const errors = (send: Send) => ({
  getErrorTotals: (siteId: string, query: ErrorTotalsQuery = {}): Promise<ErrorTotalsComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/errors`, { query }),
  getErrorSeries: (siteId: string, query: ErrorSeriesQuery = {}): Promise<ErrorSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/errors/series`, { query }),
  getErrorValues: (siteId: string, query: ErrorValuesQuery = {}): Promise<ErrorValueReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/errors/values`, { query }),
  listIssues: (siteId: string, query: IssuesQuery = {}): Promise<IssuePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/errors/issues`, { query }),
  listOccurrences: (siteId: string, query: OccurrencesQuery = {}): Promise<OccurrencePage> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/errors/occurrences`, { query }),
  getOccurrence: (siteId: string, occurrenceId: string, query: ReportQuery = {}): Promise<Occurrence> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/reports/errors/occurrences/${encodeURIComponent(occurrenceId)}`, { query }),
  getIssue: (siteId: string, issueId: string): Promise<Issue> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/issues/${encodeURIComponent(issueId)}`),
  changeIssueStatus: (siteId: string, issueId: string, draft: IssueStatusDraft): Promise<Issue> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/issues/${encodeURIComponent(issueId)}/status`, { body: draft }),
});
