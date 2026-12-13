import type { Parts, Recorder } from '../types';
import type { Delivery } from './sending';
import type { Interaction, Measured } from './types';

const flushInterval = 5000;
const scrollDelay = 300;
const mostWaiting = 20;
const mostClicks = 500;
const longestName = 40;
const deepest = 3;

export const measure = (): Measured => {
  const { scrollWidth, scrollHeight } = document.documentElement;
  return {
    viewportWidth: innerWidth,
    pageWidth: Math.max(scrollWidth, innerWidth),
    pageHeight: Math.max(scrollHeight, document.body?.scrollHeight ?? 0, innerHeight),
  };
};

const nameOf = (element: Element): string => {
  const tag = element.tagName.toLowerCase();
  const words = [element.id && `#${element.id}`, ...[...element.classList].slice(0, 2).map(name => `.${name}`)];
  const name = words.find(word => word && !/\d{3}/.test(word) && word.length < longestName);
  if (name) {
    return tag + name;
  }
  const same = [...(element.parentElement?.children ?? [])].filter(other => other.tagName === element.tagName);
  return same.length > 1 ? `${tag}:nth-of-type(${same.indexOf(element) + 1})` : tag;
};

export const describe = (target: Element): string => {
  const names: string[] = [];
  for (let element: Element | null = target; element && element !== document.body && names.length < deepest; element = element.parentElement) {
    names.unshift(nameOf(element));
    if (names[0].includes('#')) {
      break;
    }
  }
  return names.join(' > ') || 'body';
};

export const watchInteractions = (parts: Parts, leftOut: string, delivery: Delivery, sendPage: (recorder: Recorder) => void) => {
  let recorder = parts.recorder;
  let waiting: Interaction[] = [];
  let clicks = 0;
  let depth = -1;
  let isLate = false;
  let place = location.pathname;
  let early: Interaction[] = [];

  const flush = (isLeaving = false) => {
    const current = recorder;
    if (!waiting.length || !current?.heatmap) {
      return;
    }
    const body = JSON.stringify({ pass: current.pass, now: Date.now(), items: waiting });
    waiting = [];
    void delivery.post('interactions', body, isLeaving).then(async response => {
      if (response?.ok && (await response.json()).wantsPage && recorder === current) {
        sendPage(current);
      } else if (response && !response.ok && recorder === current) {
        recorder = undefined;
      }
    });
  };

  const add = (interaction: Interaction) => {
    if (location.pathname !== place) {
      early = early.length < mostWaiting ? [...early, interaction] : early;
      return;
    }
    if (!recorder?.heatmap) {
      return;
    }
    waiting = waiting.filter(item => item.number !== 0 || interaction.number !== 0);
    waiting.push(interaction);
    if (waiting.length >= mostWaiting) {
      flush();
    }
  };

  const see = () => {
    isLate = false;
    const size = measure();
    const seen = Math.min(100, Math.round(((scrollY + innerHeight) / size.pageHeight) * 100));
    if (seen > depth) {
      depth = seen;
      add({ number: 0, at: Date.now(), depth, ...size });
    }
  };

  document.addEventListener(
    'click',
    event => {
      const target = event.target as Element | null;
      if (!event.isTrusted || event.button !== 0 || clicks >= mostClicks || !target?.closest || target.closest(leftOut)) {
        return;
      }
      const size = measure();
      const within = (value: number, most: number) => Math.round(Math.max(0, Math.min(value, most)));
      add({ number: ++clicks, at: Date.now(), x: within(event.pageX, size.pageWidth), y: within(event.pageY, size.pageHeight), element: describe(target), ...size });
    },
    { capture: true, passive: true },
  );
  addEventListener(
    'scroll',
    () => {
      if (!isLate) {
        isLate = true;
        setTimeout(see, scrollDelay);
      }
    },
    { passive: true },
  );
  setInterval(() => flush(), flushInterval);
  see();

  const onView = () => {
    flush();
    recorder = parts.recorder;
    clicks = 0;
    depth = -1;
    place = location.pathname;
    const missed = early;
    early = [];
    missed.forEach(interaction => add({ ...interaction, number: interaction.number && ++clicks }));
    setTimeout(see, scrollDelay);
  };

  return { flush, onView };
};
