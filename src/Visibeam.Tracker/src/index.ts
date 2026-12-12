import { watchClicks } from './clicks';
import { mayTrack } from './consent';
import { currentSalt, newId } from './identity';
import { normalize, watchNavigation } from './navigation';
import { createSender } from './sender';
import { apiName, readSettings } from './settings';
import type { Kind, Payload, QueuedCall, TrackerApi } from './types';

type PrerenderDocument = Document & { prerendering?: boolean };

const start = () => {
  const settings = readSettings(document.currentScript as HTMLScriptElement | null);
  const page = window as unknown as Record<string, (Partial<TrackerApi> & { q?: QueuedCall[] }) | undefined>;
  const existing = page[apiName];
  if (!settings.site || existing?.track) {
    return;
  }

  const send = createSender(settings);
  let visitor = settings.visitor;
  let currentUrl = () => normalize(settings, location.href);

  const submit = async (kind: Kind, details: Partial<Payload>, onHook?: (hook: Promise<unknown>) => void) => {
    if (mayTrack(settings)) {
      await send(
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
  };

  const api: TrackerApi = {
    track: (name, properties) => submit('event', { name, properties }),
    view: details => submit('view', { ...details }),
    identify: (who, properties) => {
      visitor = typeof who === 'string' ? who : visitor;
      return submit('identify', { visitor, properties: typeof who === 'string' ? properties : who });
    },
  };
  page[apiName] = api;

  const run = () => {
    if (settings.auto) {
      const view = (url: string, referrer: string) => settings.views && void submit('view', { url, referrer });
      const first = currentUrl();
      currentUrl = watchNavigation(settings, first, view);
      watchClicks((name, properties, onHook) => void submit('event', { name, properties }, onHook));
      view(first, document.referrer);
    }
    existing?.q?.forEach(([method, ...args]) => void (api[method] as (...values: unknown[]) => unknown)(...args));
  };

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
