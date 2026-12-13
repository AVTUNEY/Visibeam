import type { Send } from '../connection.ts';
import type { Cohort, CohortDraft, CohortList } from './models.ts';

export const cohorts = (send: Send) => ({
  listCohorts: (siteId: string): Promise<CohortList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/cohorts`),
  createCohort: (siteId: string, draft: CohortDraft): Promise<Cohort> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/cohorts`, { body: draft }),
  getCohort: (siteId: string, cohortId: string): Promise<Cohort> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/cohorts/${encodeURIComponent(cohortId)}`),
  changeCohort: (siteId: string, cohortId: string, draft: CohortDraft): Promise<Cohort> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/cohorts/${encodeURIComponent(cohortId)}`, { body: draft }),
  deleteCohort: (siteId: string, cohortId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/cohorts/${encodeURIComponent(cohortId)}`),
});
