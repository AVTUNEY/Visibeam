import type { Send } from '../connection.ts';
import type { PauseState, ScheduleDeliveryList, ScheduleDetails, ScheduleEdit, ScheduleList } from './models.ts';
import type { DeliveriesQuery } from './queries.ts';

export const schedules = (send: Send) => ({
  listSchedules: (siteId: string): Promise<ScheduleList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/schedules`),
  createSchedule: (siteId: string, draft: ScheduleEdit): Promise<ScheduleDetails> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/schedules`, { body: draft }),
  listDeliveries: (siteId: string, query: DeliveriesQuery = {}): Promise<ScheduleDeliveryList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/schedules/deliveries`, { query }),
  changeSchedule: (siteId: string, scheduleId: string, draft: ScheduleEdit): Promise<ScheduleDetails> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/schedules/${encodeURIComponent(scheduleId)}`, { body: draft }),
  deleteSchedule: (siteId: string, scheduleId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/schedules/${encodeURIComponent(scheduleId)}`),
  pauseSchedule: (siteId: string, scheduleId: string, draft: PauseState): Promise<ScheduleDetails> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/schedules/${encodeURIComponent(scheduleId)}/pause`, { body: draft }),
  sendSchedule: (siteId: string, scheduleId: string): Promise<void> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/schedules/${encodeURIComponent(scheduleId)}/send`),
});
