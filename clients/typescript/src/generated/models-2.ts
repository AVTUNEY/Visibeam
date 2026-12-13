import type { BoardItem, BucketUnit, CohortActionKind, ErrorFrame, ErrorTag, EventKind, FilterField, FunnelValue } from './models-1.ts';
import type { RevenueNumbers, SessionTotals, SessionVisitor, TrafficPoint, ValueVisitors, WorkspaceDetails } from './models-3.ts';

export type FunnelValueReport = {
  period: Period;
  items: FunnelValue[];
};

export type Goal = {
  id: string;
  name: string;
  step: GoalStep;
  createdAt: string;
  updatedAt: string;
};

export type GoalComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: GoalNumbers;
  before: GoalNumbers | null;
};

export type GoalDraft = {
  name: string;
  step: GoalStep;
};

export type GoalList = {
  items: Goal[];
};

export type GoalNumbers = {
  visitors: number;
  converted: number;
  completions: number;
  rate: number | null;
  medianSeconds: number | null;
};

export type GoalStep = {
  kind: CohortActionKind;
  value: string;
  properties?: string[] | null;
};

export type GoalValue = {
  value: NamedValue;
  visitors: number;
  converted: number;
};

export type GoalValueReport = {
  period: Period;
  items: GoalValue[];
};

export type HeadlineComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: HeadlineNumbers;
  before: HeadlineNumbers | null;
};

export type HeadlineMetric = 'visitors' | 'views';

export type HeadlineNumbers = {
  visitors: number;
  visits: number;
  views: number;
  bounces: number;
  bounceRate: number | null;
  visitSeconds: number | null;
  viewsPerVisit: number | null;
};

export type Issue = {
  id: string;
  name: string;
  message: string;
  status: IssueStatus;
  reopenedAt: string | null;
  firstSeenAt: string;
  lastSeenAt: string;
};

export type IssuePage = {
  period: Period;
  comparedPeriod: Period | null;
  items: IssueRow[];
  total: number;
  page: number;
  limit: number;
};

export type IssueRow = {
  issue: Issue;
  occurrences: number;
  visits: number;
};

export type IssueStatus = 'unresolved' | 'resolved' | 'ignored';

export type IssueStatusDraft = {
  status: IssueStatus;
};

export type Journey = {
  steps: JourneyPoint[];
  visits: number;
};

export type JourneyPoint = {
  isEvent: boolean;
  name: string;
};

export type Journeys = {
  period: Period;
  visits: number;
  paths: number;
  common: Journey[];
};

export type KeyDetails = {
  person: string;
  personId: string | null;
  keyName: string;
  mayChange: boolean;
  workspaces: WorkspaceDetails[];
};

export type LinkDraft = {
  name: string;
  destination: string;
  slug?: string | null;
};

export type LinkedSession = {
  id: string;
  visitor: SessionVisitor;
  firstSeenAt: string;
  lastSeenAt: string;
};

export type LinkedSessions = {
  rows: LinkedSession[];
  total: number;
};

export type ListKind = 'pages' | 'entrypages' | 'exitpages' | 'titles' | 'referrers' | 'channels' | 'browsers' | 'operatingsystems' | 'devices' | 'screens' | 'languages' | 'countries' | 'regions' | 'cities' | 'hostnames' | 'tags' | 'queries' | 'referrerbrands';

export type NameConfirmation = {
  name: string;
};

export type NamedValue = {
  field: FilterField;
  value: string;
  name: string;
};

export type NamedValueList = {
  items: NamedValue[];
};

export type NewBoard = {
  name: string;
  description?: string | null;
  parts?: BoardItem[] | null;
};

export type NormalRange = {
  typical: number;
  low: number;
  high: number;
};

export type Note = {
  id: string;
  text: string;
  day: string;
  at: string;
  isAllDay: boolean;
  createdAt: string;
  updatedAt: string;
};

export type NoteDraft = {
  text: string;
  day: string;
  time?: string | null;
  zone?: string | null;
};

export type NoteList = {
  items: Note[];
};

export type NumberStatistics = {
  count: number;
  minimum: number | null;
  average: number | null;
  median: number | null;
  maximum: number | null;
  sum: number | null;
  percentile95: number | null;
};

export type Occurrence = {
  id: string;
  at: string;
  sessionId: string;
  name: string;
  message: string;
  stack?: string | null;
  frames?: ErrorFrame[];
  tags?: ErrorTag[];
  isHandled?: boolean;
  release?: string | null;
  environment?: string | null;
  path: string;
  hostname?: string | null;
  browser?: string | null;
  operatingSystem?: string | null;
  device?: string | null;
  screen?: string | null;
  country?: string | null;
  city?: string | null;
};

export type OccurrencePage = {
  period: Period;
  comparedPeriod: Period | null;
  items: OccurrenceRow[];
  total: number;
  page: number;
  limit: number;
};

export type OccurrenceRow = {
  id: string;
  at: string;
  sessionId: string;
  path: string;
  browser: string | null;
  operatingSystem: string | null;
  release: string | null;
  environment: string | null;
};

export type PauseState = {
  isPaused: boolean;
};

export type Period = {
  from: string;
  until: string;
  zone: string;
};

export type PixelDraft = {
  name: string;
  slug?: string | null;
};

export type Problem = {
  title: string;
  status: number;
  detail: string;
  code: string;
};

export type PropertyBreakdown = {
  rows: PropertyValueRow[];
  total: number;
  distinctValues: number;
};

export type PropertyHolder = {
  id: string;
  sessionId: string;
  at: string;
  eventName: string | null;
  path: string | null;
  properties: PropertyValue[];
};

export type PropertyHolderPage = {
  period: Period;
  comparedPeriod: Period | null;
  items: PropertyHolder[];
  total: number;
  page: number;
  limit: number;
};

export type PropertyKind = 'text' | 'number' | 'boolean' | 'date' | 'list';

export type PropertyNameCount = {
  property: string;
  name: string;
  kind: PropertyKind;
  count: number;
};

export type PropertyOverview = {
  period: Period;
  holders: number;
  values: number;
  items: PropertyNameCount[];
};

export type PropertySeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: PropertySeriesPoint[];
  pointsBefore: PropertySeriesPoint[] | null;
};

export type PropertySeriesPoint = {
  at: string;
  count: number;
};

export type PropertyValue = {
  name: string;
  kind: PropertyKind;
  text: string | null;
  number: number | null;
  date: string | null;
};

export type PropertyValueCounts = {
  period: Period;
  name: string;
  kind: PropertyKind;
  values?: PropertyBreakdown | null;
  numbers?: NumberStatistics | null;
};

export type PropertyValueRow = {
  value: string;
  count: number;
};

export type Realtime = {
  at: string;
  activeVisitors: number;
  lastHalfHour: SessionTotals;
  minutes: TrafficPoint[];
  lists: RealtimeList[];
  latest: RealtimeEvent[];
};

export type RealtimeEvent = {
  id: string;
  sessionId: string;
  at: string;
  kind: EventKind;
  name: string | null;
  path: string;
  visitor: SessionVisitor;
};

export type RealtimeList = {
  kind: ListKind;
  items: ValueVisitors[];
};

export type ReportRhythm = 'weekly' | 'monthly';

export type RetentionReport = {
  period: Period;
  items: RetentionRow[];
};

export type RetentionReturn = {
  daysLater: number;
  visitors: number;
};

export type RetentionRow = {
  day: string;
  visitors: number;
  returned: RetentionReturn[];
};

export type RevenueAnswer = {
  period: Period;
  comparedPeriod: Period | null;
  currencies: RevenueCurrency[];
  currency: string | null;
  now: RevenueNumbers | null;
  before: RevenueNumbers | null;
};

export type RevenueCurrency = {
  code: string;
  orders: number;
};
