export interface Moment {
  type: number;
  timestamp: number;
  data: any;
}

export interface Spot {
  column: number;
  row: number;
  clicks: number;
}

export interface Band {
  depth: number;
  share: number;
  text: string;
}

export interface PageView {
  width: number;
  height: number;
  columns: number;
  rows: number;
  spots: Spot[];
  bands: Band[];
}

export type Order =
  | { kind: 'open'; moments: Moment[]; speed: number; skipsIdle: boolean }
  | { kind: 'page'; moments: Moment[]; view: PageView }
  | { kind: 'play' }
  | { kind: 'pause' }
  | { kind: 'seek'; time: number }
  | { kind: 'speed'; speed: number }
  | { kind: 'skip'; skipsIdle: boolean };

export type Report =
  | { kind: 'ready' }
  | { kind: 'opened'; total: number }
  | { kind: 'time'; time: number; isPlaying: boolean }
  | { kind: 'failed' };
