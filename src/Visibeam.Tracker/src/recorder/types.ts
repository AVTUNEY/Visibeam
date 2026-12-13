export interface Node {
  type: number;
  id: number;
  tagName?: string;
  attributes?: Attributes;
  childNodes?: Node[];
  textContent?: string;
}

export type Attributes = Record<string, unknown>;

export interface Moment {
  type: number;
  timestamp: number;
  data?: any;
}

export interface Measured {
  viewportWidth: number;
  pageWidth: number;
  pageHeight: number;
}

export interface Interaction extends Measured {
  number: number;
  at: number;
  x?: number;
  y?: number;
  depth?: number;
  element?: string;
}
