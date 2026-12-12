import { findParts } from './parts';
import { isSecretName, scrub } from './scrub';
import type { CaughtError, ErrorDetails, Parts } from './types';

const mostPerMinute = 20;
const minute = 60_000;
const repeatedWithin = 1000;
const tooMany = 429;
const lengths = { name: 200, message: 2000, stack: 16_000, release: 100, environment: 50, key: 50, value: 200 };
const mostTags = 20;
const mostParts = 5;

interface Thrown {
  name?: unknown;
  message?: unknown;
  stack?: unknown;
}

const unwrap = (caught: unknown): { error: unknown; handled: boolean } => {
  if (caught instanceof ErrorEvent) {
    const place = caught.filename ? `at ${caught.filename}:${caught.lineno}:${caught.colno}` : '';
    return { error: caught.error ?? { name: 'Error', message: caught.message, stack: place }, handled: false };
  }
  return typeof PromiseRejectionEvent === 'function' && caught instanceof PromiseRejectionEvent
    ? { error: caught.reason, handled: false }
    : { error: caught, handled: true };
};

const describe = (error: unknown, handled: boolean, details: ErrorDetails, parts: Parts): CaughtError => {
  const thrown: Thrown = error !== null && typeof error === 'object' ? (error as Thrown) : { message: String(error) };
  const tags = Object.entries(details.tags ?? {}).filter(([key]) => !isSecretName(key)).slice(0, mostTags);
  return {
    name: scrub(typeof thrown.name === 'string' && thrown.name ? thrown.name : 'Error', lengths.name),
    message: scrub(typeof thrown.message === 'string' ? thrown.message : 'A value that is not an error', lengths.message),
    stack: scrub(typeof thrown.stack === 'string' ? thrown.stack : '', lengths.stack),
    handled,
    release: scrub(details.release ?? parts.settings.release, lengths.release) || undefined,
    environment: scrub(details.environment ?? parts.settings.environment, lengths.environment) || undefined,
    tags: Object.fromEntries(tags.map(([key, value]) => [scrub(key, lengths.key), scrub(value, lengths.value)])),
    fingerprint: details.fingerprint?.slice(0, mostParts).map(part => scrub(part, lengths.value)),
  };
};

const start = (parts: Parts) => {
  const seen = new WeakMap<object, number>();
  let windowStart = 0;
  let sent = 0;
  let quietUntil = 0;

  const isAllowed = (error: unknown) => {
    const now = Date.now();
    if (now - windowStart > minute) {
      windowStart = now;
      sent = 0;
    }
    if (now < quietUntil || sent >= mostPerMinute) {
      return false;
    }
    if (error !== null && typeof error === 'object') {
      if (now - (seen.get(error) ?? 0) < repeatedWithin) {
        return false;
      }
      seen.set(error, now);
    }
    sent++;
    return true;
  };

  const report = async (caught: unknown, details?: ErrorDetails) => {
    try {
      const { error, handled } = unwrap(caught);
      if (isAllowed(error)) {
        const address = parts.url().split(/[?#]/)[0];
        const status = await parts.submit('error', {
          url: address,
          title: scrub(document.title, lengths.message),
          error: describe(error, handled, details ?? {}, parts),
        });
        quietUntil = status === tooMany ? Date.now() + minute : quietUntil;
      }
    } catch {
      quietUntil = Date.now() + repeatedWithin;
    }
  };

  parts.report = (error, details) => void report(error, details);
  parts.waiting.splice(0).forEach(([error, details]) => parts.report?.(error, details));
};

const parts = findParts();
if (parts) {
  start(parts);
}
