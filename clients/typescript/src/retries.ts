export type RetryOptions = { mostAttempts?: number; longestWaitMs?: number; fetch?: typeof fetch };

const firstWaitMs = 500;
const temporary = new Set([502, 503, 504]);

const pause = (milliseconds: number, signal?: AbortSignal) =>
  new Promise<void>((resolve, reject) => {
    const stop = () => {
      clearTimeout(timer);
      reject(signal?.reason);
    };
    const timer = setTimeout(() => {
      signal?.removeEventListener('abort', stop);
      resolve();
    }, milliseconds);
    signal?.addEventListener('abort', stop, { once: true });
  });

const backoff = (attempt: number) => firstWaitMs * 2 ** (attempt - 1) * (1 + Math.random() / 2);

const askedWait = (answer: Response) => {
  const header = answer.headers.get('Retry-After');
  if (header === null) {
    return undefined;
  }

  const seconds = Number(header);
  return Math.max(0, Number.isFinite(seconds) ? seconds * 1000 : Date.parse(header) - Date.now()) || 0;
};

export const request = async (url: string, init: RequestInit, isRepeatable: boolean, options: RetryOptions = {}): Promise<Response> => {
  const { mostAttempts = 4, longestWaitMs = 60_000, fetch: send = fetch } = options;
  const signal = init.signal ?? undefined;
  for (let attempt = 1; ; attempt++) {
    let wait = backoff(attempt);
    try {
      const answer = await send(url, init);
      const mayRepeat = answer.status === 429 || (isRepeatable && temporary.has(answer.status));
      wait = askedWait(answer) ?? wait;
      if (!mayRepeat || attempt >= mostAttempts || wait > longestWaitMs) {
        return answer;
      }

      await answer.body?.cancel();
    } catch (error) {
      if (!isRepeatable || attempt >= mostAttempts || signal?.aborted) {
        throw error;
      }
    }

    await pause(wait, signal);
  }
};
