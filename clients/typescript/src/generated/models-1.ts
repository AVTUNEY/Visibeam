import type { FunnelNumbers, GoalStep, HeadlineMetric, HeadlineNumbers, HeatSpot, NamedValue, NormalRange, Period, PropertyKind } from './models-2.ts';
import type { SessionVisitor } from './models-3.ts';
import type { WebVital, WidthClass, WidthCount } from './models-4.ts';

export type AlertMetric = 'visitors' | 'views' | 'event' | 'bouncerate';

export type AlertPeriod = 'hour' | 'day';

export type AlertRuleDetails = {
  id: string;
  metric: AlertMetric;
  event: string | null;
  test: AlertTest;
  threshold: number | null;
  period: AlertPeriod;
  zone: string;
  recipients: string[];
  isPaused: boolean;
  createdAt: string;
  updatedAt: string;
};

export type AlertRuleEdit = {
  metric: AlertMetric;
  test: AlertTest;
  period: AlertPeriod;
  event?: string | null;
  threshold?: number | null;
  recipients?: string[] | null;
  zone?: string | null;
};

export type AlertRuleList = {
  items: AlertRuleDetails[];
};

export type AlertTest = 'above' | 'below' | 'unusual';

export type AlertTrial = {
  periodsChecked: number;
  hasEnoughHistory: boolean;
  fired: AlertTrialPeriod[];
};

export type AlertTrialPeriod = {
  period: Period;
  value: number | null;
  normal: NormalRange | null;
};

export type Attribution = {
  period: Period;
  model: AttributionModel;
  conversions: number;
  visitors: number;
  visits: number;
  fromKnownSource: number;
  credits: AttributionCredit[];
};

export type AttributionCredit = {
  source: AttributionSource;
  value: string;
  visitors: number;
};

export type AttributionModel = 'first' | 'last';

export type AttributionSource = 'referrer' | 'adplatform' | 'campaignsource' | 'campaignmedium' | 'campaignname' | 'campaigncontent' | 'campaignterm';

export type BoardDetails = {
  id: string;
  name: string;
  description: string;
  parts: BoardItem[];
  createdAt: string;
  updatedAt: string;
};

export type BoardEdit = {
  name: string;
  parts: BoardItem[];
  basedOn: string;
  description?: string | null;
};

export type BoardFigure = 'visitors' | 'views' | 'events';

export type BoardHeight = 'low' | 'medium' | 'tall';

export type BoardItem = {
  id?: string | null;
  kind: BoardPartKind;
  siteId?: string | null;
  title?: string | null;
  width?: BoardWidth | null;
  height?: BoardHeight | null;
  figure?: BoardFigure | null;
  field?: FilterField | null;
  reportId?: string | null;
  event?: string | null;
  property?: string | null;
  propertyKind?: PropertyKind | null;
  vital?: WebVital | null;
  currency?: string | null;
  words?: string | null;
};

export type BoardList = {
  items: BoardDetails[];
};

export type BoardPartKind = 'figures' | 'chart' | 'list' | 'map' | 'weekly' | 'now' | 'goal' | 'funnel' | 'campaigns' | 'revenue' | 'property' | 'vital' | 'words';

export type BoardWidth = 'third' | 'half' | 'twothirds' | 'full';

export type BucketUnit = 'minute' | 'hour' | 'day' | 'month' | 'year';

export type Buyer = {
  sessionId: string;
  visitor: SessionVisitor;
  amount: string;
  orders: number;
  lastOrderAt: string;
};

export type BuyerPage = {
  period: Period;
  comparedPeriod: Period | null;
  items: Buyer[];
  total: number;
  page: number;
  limit: number;
};

export type ChangedValue = {
  values: NamedValue[];
  country: string | null;
  now: HeadlineNumbers;
  before: HeadlineNumbers;
};

export type ChangedValuePage = {
  period: Period;
  comparedPeriod: Period | null;
  items: ChangedValue[];
  total: number;
  page: number;
  limit: number;
};

export type ChangeExplanation = {
  period: Period;
  comparedPeriod: Period;
  metric: HeadlineMetric;
  now: number;
  before: number;
  difference: number;
  normalVariation: number;
  hasMoved: boolean;
  causes: ExplanationCause[];
};

export type ClickedElement = {
  element: string;
  clicks: number;
  visits: number;
};

export type ClickHeatmap = {
  period: Period;
  path: string;
  width: WidthClass;
  widths: WidthCount[];
  clicks: number;
  visits: number;
  spots: HeatSpot[];
  elements: ClickedElement[];
};

export type Cohort = {
  id: string;
  name: string;
  action: CohortAction;
  range: string;
  filters: string[];
  properties: string[];
  matchAny: boolean;
  createdAt: string;
  updatedAt: string;
};

export type CohortAction = {
  kind: CohortActionKind;
  value: string;
};

export type CohortActionKind = 'page' | 'event';

export type CohortDraft = {
  name: string;
  action: CohortAction;
  range: string;
  filters?: string[] | null;
  properties?: string[] | null;
  matchAny?: boolean;
};

export type CohortList = {
  items: Cohort[];
};

export type ConversionPoint = {
  at: string;
  entered: number;
  converted: number;
};

export type ConversionSeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: ConversionPoint[];
  pointsBefore: ConversionPoint[] | null;
};

export type CopyName = {
  name: string;
};

export type DashboardEdit = {
  parts: BoardItem[];
  basedOn?: string | null;
};

export type DayOfWeek = 'sunday' | 'monday' | 'tuesday' | 'wednesday' | 'thursday' | 'friday' | 'saturday';

export type ErrorFrame = {
  file: string;
  function: string | null;
  line: number;
  column: number;
};

export type ErrorPoint = {
  at: string;
  occurrences: number;
  visits: number;
};

export type ErrorSeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: ErrorPoint[];
  pointsBefore: ErrorPoint[] | null;
};

export type ErrorTag = {
  key: string;
  value: string;
};

export type ErrorTotals = {
  occurrences: number;
  visits: number;
  issues: number;
};

export type ErrorTotalsComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: ErrorTotals;
  before: ErrorTotals | null;
};

export type ErrorValue = {
  value: string;
  occurrences: number;
};

export type ErrorValueReport = {
  period: Period;
  items: ErrorValue[];
};

export type EventKind = 'view' | 'custom' | 'linkclick' | 'pixelview' | 'identify' | 'vitals' | 'error';

export type EventLogPage = {
  period: Period;
  comparedPeriod: Period | null;
  items: EventLogRow[];
  total: number;
  page: number;
  limit: number;
};

export type EventLogRow = {
  id: string;
  sessionId: string;
  at: string;
  name: string | null;
  path: string;
  country: string | null;
  city: string | null;
  browser: string | null;
  device: string | null;
  properties: number;
};

export type EventName = {
  name: string;
  events: number;
  visitors: number;
};

export type EventNameReport = {
  period: Period;
  items: EventName[];
};

export type EventSeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: EventSeriesPoint[];
  pointsBefore: EventSeriesPoint[] | null;
};

export type EventSeriesPoint = {
  at: string;
  events: number;
  visitors: number;
};

export type EventTotals = {
  events: number;
  visitors: number;
  visits: number;
  names: number;
};

export type EventTotalsComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: EventTotals;
  before: EventTotals | null;
};

export type ExplanationCause = {
  value: NamedValue;
  now: number;
  before: number;
  difference: number;
  shareOfDifference: number | null;
};

export type FilterField = 'path' | 'title' | 'query' | 'referrer' | 'hostname' | 'tag' | 'campaignsource' | 'campaignmedium' | 'campaignname' | 'campaigncontent' | 'campaignterm' | 'browser' | 'operatingsystem' | 'device' | 'screen' | 'language' | 'country' | 'region' | 'city' | 'distinctid' | 'entrypage' | 'exitpage' | 'channel' | 'event' | 'referrerbrand' | 'fullpath';

export type FiredAlert = {
  id: string;
  ruleId: string;
  metric: AlertMetric;
  event: string | null;
  test: AlertTest;
  threshold: number | null;
  period: Period;
  value: number;
  normal: NormalRange | null;
  firedAt: string;
  notifiedAt: string | null;
};

export type FiredAlertList = {
  items: FiredAlert[];
};

export type Funnel = {
  id: string;
  name: string;
  steps: GoalStep[];
  windowMinutes: number;
  isStrict: boolean;
  createdAt: string;
  updatedAt: string;
};

export type FunnelComparison = {
  period: Period;
  comparedPeriod: Period | null;
  now: FunnelNumbers;
  before: FunnelNumbers | null;
};

export type FunnelDraft = {
  name: string;
  steps: GoalStep[];
  windowMinutes: number;
  isStrict?: boolean;
};

export type FunnelList = {
  items: Funnel[];
};
