import { watchClicks } from './clicks';
import { mayTrack } from './consent';
import { currentSalt, newId } from './identity';
import { normalize, watchNavigation } from './navigation';
import { createSender } from './sender';
import { apiName, readSettings } from './settings';
import { loadPart, partsKey } from './parts';
import type { ErrorDetails, Kind, Parts, Payload, QueuedCall, TrackerApi } from './types';

type PrerenderDocument = Document & { prerendering?: boolean };

const start = () => {
  const script = document.currentScript as HTMLScriptElement | null;
  const settings = readSettings(script);
  const page = window as unknown as Record<string, (Partial<TrackerApi> & { q?: QueuedCall[] }) | undefined>;
  const existing = page[apiName];
  if (!settings.site || existing?.track) {
    return;
  }

  const send = createSender(settings, recorder => {
    parts.recorder = recorder;
    if (parts.onRecorder) {
      parts.onRecorder();
    } else if (recorder && !isLoaded) {
      isLoaded = true;
      loadPart(script, 'recorder');
    }
  });
  let visitor = settings.visitor;
  let isLoaded = false;
  let currentUrl = () => normalize(settings, location.href);

  const submit = async (kind: Kind, details: Partial<Payload>, onHook?: (hook: Promise<unknown>) => void) => {
    if (mayTrack(settings)) {
      if (kind === 'view') {
        parts.view = { url: details.url || currentUrl(), title: details.title || document.title, at: performance.now() };
        parts.onView?.();
      }
      return send(
        {
          id: newId(),
          site: settings.site,
          kind,
          url: currentUrl(),
          host: location.hostname,
          title: document.title,
          screen: `${screen.width}x${screen.height}`,
          language: navigator.language,
          tag: settings.tag,
          visitor,
          salt: currentSalt(settings.salt, settings.saltRotation),
          ...details,
        },
        onHook,
      );
    }
    return undefined;
  };

  const parts: Parts = { settings, submit, url: () => currentUrl(), waiting: [] };
  const report = (error: unknown, details?: ErrorDetails) => {
    if (settings.errors) {
      parts.report ? parts.report(error, details) : parts.waiting.push([error, details]);
    }
  };

  const api: TrackerApi = {
    track: (name, properties) => submit('event', { name, properties }),
    view: details => submit('view', { ...details }),
    identify: (who, properties) => {
      visitor = typeof who === 'string' ? who : visitor;
      return submit('identify', { visitor, properties: typeof who === 'string' ? properties : who });
    },
    report,
  };
  page[apiName] = api;
  (api as unknown as Record<string, Parts>)[partsKey] = parts;

  const run = () => {
    if (mayTrack(settings)) {
      if (settings.vitals) {
        loadPart(script, 'vitals');
      }
      if (settings.errors) {
        loadPart(script, 'errors');
      }
    }
    if (settings.auto) {
      const view = (url: string, referrer: string) => settings.views && void submit('view', { url, referrer });
      const first = currentUrl();
      currentUrl = watchNavigation(settings, first, view);
      watchClicks((name, properties, onHook) => void submit('event', { name, properties }, onHook));
      view(first, document.referrer);
    }
    existing?.q?.forEach(([method, ...args]) => void (api[method] as (...values: unknown[]) => unknown)(...args));
  };

  if (settings.errors) {
    addEventListener('error', event => report(event));
    addEventListener('unhandledrejection', event => report(event));
  }

  const runWhenShown = () => {
    if ((document as PrerenderDocument).prerendering) {
      document.addEventListener('prerenderingchange', run, { once: true });
    } else {
      run();
    }
  };

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', runWhenShown, { once: true });
  } else {
    runWhenShown();
  }
};

start();
