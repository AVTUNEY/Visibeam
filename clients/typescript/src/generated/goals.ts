import type { Send } from '../connection.ts';
import type { ConversionSeries, Goal, GoalComparison, GoalDraft, GoalList, GoalValueReport } from './models.ts';
import type { GoalSeriesQuery, GoalValuesQuery, ReportQuery } from './queries.ts';

export const goals = (send: Send) => ({
  listGoals: (siteId: string): Promise<GoalList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/goals`),
  createGoal: (siteId: string, draft: GoalDraft): Promise<Goal> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/goals`, { body: draft }),
  getGoal: (siteId: string, goalId: string): Promise<Goal> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/goals/${encodeURIComponent(goalId)}`),
  changeGoal: (siteId: string, goalId: string, draft: GoalDraft): Promise<Goal> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/goals/${encodeURIComponent(goalId)}`, { body: draft }),
  deleteGoal: (siteId: string, goalId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/goals/${encodeURIComponent(goalId)}`),
  getGoalNumbers: (siteId: string, goalId: string, query: ReportQuery = {}): Promise<GoalComparison> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/goals/${encodeURIComponent(goalId)}/numbers`, { query }),
  getGoalSeries: (siteId: string, goalId: string, query: GoalSeriesQuery = {}): Promise<ConversionSeries> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/goals/${encodeURIComponent(goalId)}/series`, { query }),
  getGoalValues: (siteId: string, goalId: string, query: GoalValuesQuery = {}): Promise<GoalValueReport> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/goals/${encodeURIComponent(goalId)}/values`, { query }),
});
