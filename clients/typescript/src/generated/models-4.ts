import type { BucketUnit, DayOfWeek } from './models-1.ts';
import type { NamedValue, Period } from './models-2.ts';
import type { VitalGrade } from './models-3.ts';

export type VitalNumbers = {
  vital: WebVital;
  spread: VitalSpread;
  grade: VitalGrade | null;
  good: number;
  fair: number;
  poor: number;
};

export type VitalPoint = {
  at: string;
  spread: VitalSpread;
};

export type VitalSeries = {
  period: Period;
  comparedPeriod: Period | null;
  unit: BucketUnit;
  points: VitalPoint[];
  pointsBefore: VitalPoint[] | null;
};

export type VitalSpread = {
  median: number | null;
  typical: number | null;
  slowest: number | null;
  measured: number;
};

export type VitalValue = {
  value: NamedValue;
  country: string | null;
  spread: VitalSpread;
};

export type VitalValueReport = {
  period: Period;
  items: VitalValue[];
};

export type WebVital = 'lcp' | 'inp' | 'cls' | 'fcp' | 'ttfb';

export type WeeklyVisitors = {
  day: DayOfWeek;
  hour: number;
  visitors: number;
};

export type WeeklyVisitorsReport = {
  period: Period;
  items: WeeklyVisitors[];
};

export type WidthClass = 'wide' | 'medium' | 'narrow';

export type WidthCount = {
  width: WidthClass;
  visits: number;
};

export type WorkspaceDetails = {
  id: string;
  name: string;
  slug: string;
  mayChange: boolean;
  isClosed: boolean;
};

export type WorkspaceList = {
  items: WorkspaceDetails[];
};
