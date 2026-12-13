import { apiName } from './settings';
import type { Parts } from './types';

export const partsKey = '_';

export const loadPart = (main: HTMLScriptElement | null, name: string) => {
  if (main?.src) {
    const part = document.createElement('script');
    part.src = main.src.replace(/(\.js)?(\?.*)?$/, `.${name}.js$2`);
    part.nonce = main.nonce;
    document.head.append(part);
  }
};

export const findParts = (): Parts | undefined => (window as unknown as Record<string, Record<string, Parts> | undefined>)[apiName]?.[partsKey];
