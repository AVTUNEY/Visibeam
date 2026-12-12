export type Value = string | number | boolean | null | Value[] | { [key: string]: Value };

export type Properties = Record<string, Value>;

export type Kind = 'view' | 'event' | 'identify';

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
}

export type BeforeSend = (payload: Payload) => Payload | null | undefined | false | Promise<Payload | null | undefined | false>;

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
}

export interface TrackerApi {
  track: (name: string, properties?: Properties) => Promise<void>;
  view: (page?: { url?: string; title?: string; referrer?: string }) => Promise<void>;
  identify: (visitor: string | Properties, properties?: Properties) => Promise<void>;
}

export type QueuedCall = [keyof TrackerApi, ...unknown[]];
