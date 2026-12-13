import type { Payload, Settings } from './types';

const retryDelays = [1000, 5000, 15000];
const busy = 503;
const unknownSite = 404;

export const createSender = (settings: Settings) => {
  let isStopped = false;

  const post = async (body: string, attempt: number): Promise<number | undefined> => {
    let shouldRetry = true;
    let status: number | undefined;
    try {
      const response = await fetch(settings.endpoint, {
        method: 'POST',
        body,
        keepalive: true,
        credentials: settings.credentials,
      });
      status = response.status;
      isStopped = isStopped || status === unknownSite;
      shouldRetry = status === busy;
    } catch {
      shouldRetry = true;
    }

    if (shouldRetry && attempt < retryDelays.length) {
      setTimeout(() => void post(body, attempt + 1), retryDelays[attempt]);
    }
    return status;
  };

  return async (payload: Payload, onHook?: (hook: Promise<unknown>) => void): Promise<number | undefined> => {
    if (isStopped) {
      return undefined;
    }

    let edited: Payload | null | undefined | false = payload;
    const hook = settings.beforeSend();
    if (hook) {
      try {
        const answer = hook(payload);
        if (answer instanceof Promise) {
          onHook?.(answer);
        }
        edited = await answer;
      } catch {
        return undefined;
      }
    }

    if (edited) {
      return post(JSON.stringify(edited), 0);
    }
    return undefined;
  };
};
