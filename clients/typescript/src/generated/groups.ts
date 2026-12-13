import type { Send } from '../connection.ts';
import { alerts } from './alerts.ts';
import { boards } from './boards.ts';
import { cohorts } from './cohorts.ts';
import { errors } from './errors.ts';
import { events } from './events.ts';
import { funnels } from './funnels.ts';
import { goals } from './goals.ts';
import { linksPixels } from './linksPixels.ts';
import { notes } from './notes.ts';
import { replaysHeatmaps } from './replaysHeatmaps.ts';
import { reports } from './reports.ts';
import { revenue } from './revenue.ts';
import { schedules } from './schedules.ts';
import { segments } from './segments.ts';
import { sessions } from './sessions.ts';
import { shares } from './shares.ts';
import { sites } from './sites.ts';
import { vitals } from './vitals.ts';
import { workspaces } from './workspaces.ts';

export const groups = (send: Send) => ({
  alerts: alerts(send),
  boards: boards(send),
  cohorts: cohorts(send),
  errors: errors(send),
  events: events(send),
  funnels: funnels(send),
  goals: goals(send),
  linksPixels: linksPixels(send),
  notes: notes(send),
  replaysHeatmaps: replaysHeatmaps(send),
  reports: reports(send),
  revenue: revenue(send),
  schedules: schedules(send),
  segments: segments(send),
  sessions: sessions(send),
  shares: shares(send),
  sites: sites(send),
  vitals: vitals(send),
  workspaces: workspaces(send),
});
