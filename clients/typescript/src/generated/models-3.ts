import type { BucketUnit, EventKind } from './models-1.ts';
import type { HeadlineNumbers, LinkedSessions, ListKind, NamedValue, Period, PropertyValue } from './models-2.ts';
import type { VitalNumbers, WidthClass, WidthCount } from './models-4.ts';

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

export type Replay = {
  visitId: string;
  sessionId: string;
  visitor: SessionVisitor;
  startedAt: string;
  endedAt: string;
  seconds: number;
  pages: number;
  firstPath: string | null;
  name: string | null;
  isSaved: boolean;
};

export type ReplayPage = {
  period: Period;
  comparedPeriod: Period | null;
  items: Replay[];
  total: number;
  page: number;
  limit: number;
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

export type RevenueEventReport = {
  period: Period;
  items: RevenueEventRow[];
};

export type RevenueEventRow = {
  name: string;
  amount: string;
  orders: number;
};

export type RevenueNumbers = {
  amount: string;
  orders: number;
  buyers: number;
  visitors: number;
  averageOrder: string | null;
  perVisitor: string | null;
};

export type RevenueSeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: RevenueSeriesPoint[];
  pointsBefore: RevenueSeriesPoint[] | null;
};

export type RevenueSeriesPoint = {
  at: string;
  amount: string;
  orders: number;
};

export type RevenueValue = {
  value: NamedValue;
  country: string | null;
  amount: string;
  orders: number;
  buyers: number;
};

export type RevenueValueReport = {
  period: Period;
  items: RevenueValue[];
};

export type ScheduleDelivery = {
  id: string;
  scheduleId: string;
  from: string;
  until: string;
  isScheduled: boolean;
  recipients: number;
  sentAt: string;
};

export type ScheduleDeliveryList = {
  items: ScheduleDelivery[];
};

export type ScheduleDetails = {
  id: string;
  rhythm: ReportRhythm;
  hour: number;
  zone: string;
  recipients: string[];
  isPaused: boolean;
  nextAt: string;
  createdAt: string;
  updatedAt: string;
};

export type ScheduleEdit = {
  rhythm: ReportRhythm;
  hour: number;
  recipients?: string[] | null;
  zone?: string | null;
};

export type ScheduleList = {
  items: ScheduleDetails[];
};

export type ScrollHeatmap = {
  period: Period;
  path: string;
  width: WidthClass;
  widths: WidthCount[];
  visits: number;
  typicalDepth: number | null;
  steps: ScrollStep[];
};

export type ScrollStep = {
  depth: number;
  visits: number;
};

export type Segment = {
  id: string;
  name: string;
  filters: string[];
  properties: string[];
  matchAny: boolean;
  createdAt: string;
  updatedAt: string;
};

export type SegmentDraft = {
  name: string;
  filters?: string[] | null;
  properties?: string[] | null;
  matchAny?: boolean;
};

export type SegmentList = {
  items: Segment[];
};

export type SessionActivityEvent = {
  id: string;
  visitId: string;
  at: string;
  kind: EventKind;
  name: string | null;
  path: string;
  referrer: string | null;
  properties: PropertyValue[];
};

export type SessionActivityEventList = {
  items: SessionActivityEvent[];
};

export type SessionDetails = {
  profile: SessionProfile;
  properties: PropertyValue[];
  linked: LinkedSessions;
};

export type SessionPage = {
  period: Period;
  comparedPeriod: Period | null;
  items: SessionRow[];
  total: number;
  page: number;
  limit: number;
};

export type SessionProfile = {
  id: string;
  visitor: SessionVisitor;
  language?: string | null;
  screen?: string | null;
  firstReferrer?: string | null;
  firstSeenAt: string;
  lastSeenAt: string;
  visits?: number;
  views?: number;
  events?: number;
  totalSeconds?: number;
};

export type SessionRow = {
  id: string;
  visitor: SessionVisitor;
  visits: number;
  views: number;
  events: number;
  firstActivityAt: string;
  lastActivityAt: string;
};

export type SessionTotals = {
  visitors: number;
  visits: number;
  views: number;
  events: number;
  countries: number;
};

export type SessionTotalsComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: SessionTotals;
  before: SessionTotals | null;
};

export type SessionVisitor = {
  identity?: string | null;
  country?: string | null;
  region?: string | null;
  city?: string | null;
  device?: string | null;
  browser?: string | null;
  operatingSystem?: string | null;
};

export type ShareLink = {
  id: string;
  name: string;
  slug: string;
  path: string;
  isOn: boolean;
  hasPassword: boolean;
  lastDay: string | null;
  zone: string;
  range: string | null;
  allowsFilters: boolean;
  showsNotes: boolean;
  theme: ShareTheme;
  sections: string[];
  properties: string[];
  frameOrigins: string[];
  createdAt: string;
  updatedAt: string;
};

export type ShareLinkDraft = {
  name: string;
  slug?: string | null;
  lastDay?: string | null;
  zone?: string | null;
  range?: string | null;
  allowsFilters?: boolean;
  showsNotes?: boolean;
  theme?: ShareTheme;
  sections?: ShareSection[] | null;
  properties?: string[] | null;
  frameOrigins?: string[] | null;
};

export type ShareLinkList = {
  items: ShareLink[];
};

export type ShareSection = 'overview' | 'realtime' | 'breakdown' | 'compare' | 'events' | 'goals' | 'funnels' | 'journeys' | 'retention' | 'campaigns' | 'revenue' | 'attribution' | 'vitals';

export type ShareTheme = 'system' | 'light' | 'dark';

export type SiteActivity = {
  firstEventAt: string | null;
  lastEventAt: string | null;
  activeVisitors: number;
};

export type SiteDraft = {
  name: string;
  domain: string;
};

export type SiteKind = 'website' | 'link' | 'pixel';

export type SiteVisitors = {
  siteId: string;
  visitors: number;
  halfDays: number[];
};

export type SiteVisitorsList = {
  items: SiteVisitors[];
};

export type SwitchState = {
  isOn: boolean;
};

export type TrackedSite = {
  id: string;
  workspaceId: string;
  kind: SiteKind;
  name: string;
  domain: string;
  slug: string | null;
  destination: string | null;
  address: string | null;
  createdAt: string;
  dataFrom: string | null;
};

export type TrackedSiteList = {
  items: TrackedSite[];
};

export type TrafficPoint = {
  at: string;
  visitors: number;
  views: number;
};

export type TrafficSeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: TrafficPoint[];
  pointsBefore: TrafficPoint[] | null;
};

export type ValuePage = {
  period: Period;
  comparedPeriod: Period | null;
  items: ValueRow[];
  total: number;
  page: number;
  limit: number;
};

export type ValueRow = {
  values: NamedValue[];
  country: string | null;
  numbers: HeadlineNumbers;
};

export type ValueVisitors = {
  value: NamedValue;
  country: string | null;
  visitors: number;
};

export type VitalGrade = 'good' | 'fair' | 'poor';

export type VitalList = {
  items: VitalNumbers[];
};

export type VitalListComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: VitalList;
  before: VitalList | null;
};
