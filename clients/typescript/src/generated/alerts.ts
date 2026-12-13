import type { Send } from '../connection.ts';
import type { AlertRuleDetails, AlertRuleEdit, AlertRuleList, AlertTrial, FiredAlertList, PauseState } from './models.ts';
import type { AlertRuleQuery, AlertsQuery } from './queries.ts';

export const alerts = (send: Send) => ({
  listAlerts: (siteId: string, query: AlertsQuery = {}): Promise<FiredAlertList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/alerts`, { query }),
  listAlertRules: (siteId: string): Promise<AlertRuleList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/alert-rules`),
  createAlertRule: (siteId: string, draft: AlertRuleEdit): Promise<AlertRuleDetails> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/alert-rules`, { body: draft }),
  tryAlertRule: (siteId: string, query: AlertRuleQuery = {}): Promise<AlertTrial> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/alert-rules/trial`, { query }),
  changeAlertRule: (siteId: string, ruleId: string, draft: AlertRuleEdit): Promise<AlertRuleDetails> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/alert-rules/${encodeURIComponent(ruleId)}`, { body: draft }),
  deleteAlertRule: (siteId: string, ruleId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/alert-rules/${encodeURIComponent(ruleId)}`),
  pauseAlertRule: (siteId: string, ruleId: string, draft: PauseState): Promise<AlertRuleDetails> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/alert-rules/${encodeURIComponent(ruleId)}/pause`, { body: draft }),
});
