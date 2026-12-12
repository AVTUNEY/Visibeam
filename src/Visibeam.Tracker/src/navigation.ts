import type { Settings } from './types';

const titleDelay = 200;

export const normalize = (settings: Settings, url: string): string => {
  try {
    const address = new URL(url, location.href);
    if (settings.dropQuery) {
      address.search = '';
    }
    if (settings.dropHash) {
      address.hash = '';
    }
    return address.href;
  } catch {
    return url;
  }
};

const withoutHash = (url: string) => url.split('#')[0];

export const watchNavigation = (settings: Settings, start: string, onView: (url: string, referrer: string) => void) => {
  let current = start;
  let flush: (() => void) | undefined;

  const moveTo = (next: string) => {
    if (next === current) {
      return;
    }

    flush?.();
    const referrer = current;
    current = next;
    const timer = setTimeout(() => flush?.(), titleDelay);
    flush = () => {
      flush = undefined;
      clearTimeout(timer);
      onView(next, referrer);
    };
  };

  const wrap = (method: 'pushState' | 'replaceState') => {
    const original = history[method];
    history[method] = function (this: History, ...args: Parameters<History['pushState']>) {
      const result = original.apply(this, args);
      if (args[2] != null) {
        moveTo(normalize(settings, location.href));
      }
      return result;
    };
  };

  wrap('pushState');
  wrap('replaceState');
  addEventListener('popstate', () => {
    const next = normalize(settings, location.href);
    if (withoutHash(next) !== withoutHash(current)) {
      moveTo(next);
    }
  });
  addEventListener('pagehide', () => flush?.());
  addEventListener('pageshow', event => {
    if (event.persisted) {
      onView(current, '');
    }
  });

  return () => current;
};
