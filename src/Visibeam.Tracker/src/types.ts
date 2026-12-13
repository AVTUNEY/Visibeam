export type Value = string | number | boolean | null | Value[] | { [key: string]: Value };

export type Properties = Record<string, Value>;

export type Kind = 'view' | 'event' | 'identify' | 'vitals' | 'error';

export interface Payload {
  id: string;
  site: string;
  kind: Kind;
  url: string;
  host: string;
  referrer?: string;
  title: string;
  screen: string;
  language: string;
  tag?: string;
  visitor?: string;
  salt?: string;
  name?: string;
  properties?: Properties;
  vitals?: Vitals;
  error?: CaughtError;
}

export type BeforeSend = (payload: Payload) => Payload | null | undefined | false | Promise<Payload | null | undefined | false>;

export interface Vitals {
  lcp?: number;
  inp?: number;
  cls?: number;
  fcp?: number;
  ttfb?: number;
  age?: number;
}

export interface ErrorDetails {
  tags?: Record<string, unknown>;
  release?: string;
  environment?: string;
  fingerprint?: string[];
}

export interface CaughtError extends ErrorDetails {
  name: string;
  message: string;
  stack?: string;
  handled: boolean;
}

export interface Settings {
  site: string;
  endpoint: string;
  tag?: string;
  salt?: string;
  saltRotation?: string;
  domains: string[];
  auto: boolean;
  views: boolean;
  respectDoNotTrack: boolean;
  dropQuery: boolean;
  dropHash: boolean;
  credentials: RequestCredentials;
  beforeSend: () => BeforeSend | undefined;
  vitals: boolean;
  errors: boolean;
  release?: string;
  environment?: string;
}

export interface Recorder {
  pass: string;
  replay: boolean;
  heatmap: boolean;
  strict: boolean;
  longest: number;
  leftOut: string;
}

export interface Parts {
  settings: Settings;
  submit: (kind: Kind, details: Partial<Payload>) => Promise<number | undefined>;
  url: () => string;
  view?: { url: string; title: string; at: number };
  onView?: () => void;
  recorder?: Recorder;
  onRecorder?: () => void;
  report?: (error: unknown, details?: ErrorDetails) => void;
  waiting: [unknown, ErrorDetails?][];
}

export interface TrackerApi {
  track: (name: string, properties?: Properties) => Promise<unknown>;
  view: (page?: { url?: string; title?: string; referrer?: string }) => Promise<unknown>;
  identify: (visitor: string | Properties, properties?: Properties) => Promise<unknown>;
  report: (error: unknown, details?: ErrorDetails) => void;
}

export type QueuedCall = [keyof TrackerApi, ...unknown[]];
