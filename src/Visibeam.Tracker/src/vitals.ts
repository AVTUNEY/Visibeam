import { findParts } from './parts';
import type { Parts, Vitals } from './types';

type Entry = PerformanceEntry & { value: number; hadRecentInput: boolean; interactionId?: number; responseStart: number; activationStart?: number };

interface Measurement {
  url?: string;
  title?: string;
  seenAt: number;
  at: number;
  isLoad: boolean;
  values: Vitals;
  interactions: Map<number, number>;
  shift: { first: number; last: number; value: number };
  isSent: boolean;
}

const longestGap = 1000;
const longestWindow = 5000;
const slowInteraction = 40;
const interactionsPerOutlier = 50;

const begin = (parts: Parts, isLoad: boolean): Measurement => ({
  url: parts.view?.url,
  title: parts.view?.title,
  seenAt: parts.view?.at ?? performance.now(),
  at: isLoad ? 0 : performance.now(),
  isLoad,
  values: {},
  interactions: new Map(),
  shift: { first: 0, last: 0, value: 0 },
  isSent: false,
});

const start = (parts: Parts) => {
  const observers: [PerformanceObserver, (entry: Entry) => void][] = [];
  let hiddenAt = document.visibilityState === 'hidden' ? 0 : Infinity;
  let activatedAt = 0;
  let current = begin(parts, true);

  const observe = (type: string, read: (entry: Entry) => void, options = {}) => {
    try {
      const observer = new PerformanceObserver(list => (list.getEntries() as Entry[]).forEach(read));
      observer.observe({ type, buffered: true, ...options });
      observers.push([observer, read]);
      return PerformanceObserver.supportedEntryTypes.includes(type);
    } catch {
      return false;
    }
  };

  const readPaint = (name: 'fcp' | 'lcp') => (entry: Entry) => {
    if (current.isLoad && entry.startTime < hiddenAt && (name === 'lcp' || entry.name === 'first-contentful-paint')) {
      current.values[name] = Math.max(entry.startTime - activatedAt, 0);
    }
  };

  const readShift = (entry: Entry) => {
    if (entry.hadRecentInput || entry.startTime < current.at) {
      return;
    }

    const { shift } = current;
    const continues = shift.value > 0 && entry.startTime - shift.last < longestGap && entry.startTime - shift.first < longestWindow;
    shift.first = continues ? shift.first : entry.startTime;
    shift.value = (continues ? shift.value : 0) + entry.value;
    shift.last = entry.startTime;
    current.values.cls = Math.max(current.values.cls ?? 0, shift.value);
  };

  const readInteraction = (entry: Entry) => {
    if (entry.interactionId && entry.startTime >= current.at) {
      current.interactions.set(entry.interactionId, Math.max(entry.duration, current.interactions.get(entry.interactionId) ?? 0));
    }
  };

  const send = () => {
    observers.forEach(([observer, read]) => (observer.takeRecords() as Entry[]).forEach(read));
    const measured = current;
    if (measured.isSent) {
      return;
    }

    const slowest = [...measured.interactions.values()].sort((left, right) => right - left);
    const values: Vitals = { ...measured.values };
    if (slowest.length) {
      values.inp = slowest[Math.floor(slowest.length / interactionsPerOutlier)];
    }
    if (seesShifts) {
      values.cls ??= 0;
    }
    if (Object.keys(values).length) {
      measured.isSent = true;
      values.age = (performance.now() - measured.seenAt) / 1000;
      void parts.submit('vitals', { url: measured.url ?? parts.url(), title: measured.title ?? document.title, vitals: values });
    }
  };

  observe('navigation', entry => {
    activatedAt = entry.activationStart ?? 0;
    if (entry.responseStart > 0 && current.isLoad) {
      current.values.ttfb = Math.max(entry.responseStart - activatedAt, 0);
    }
  });
  observe('paint', readPaint('fcp'));
  observe('largest-contentful-paint', readPaint('lcp'));
  const seesShifts = observe('layout-shift', readShift);
  observe('event', readInteraction, { durationThreshold: slowInteraction });
  observe('first-input', readInteraction);

  let isFirstView = !parts.view;
  parts.onView = () => {
    if (isFirstView) {
      isFirstView = false;
      current = { ...current, url: parts.view?.url, title: parts.view?.title, seenAt: performance.now() };
      return;
    }
    send();
    current = begin(parts, false);
  };
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') {
      hiddenAt = Math.min(hiddenAt, performance.now());
      send();
    }
  });
  addEventListener('pagehide', send);
};

const parts = findParts();
if (parts && typeof PerformanceObserver === 'function') {
  start(parts);
}
