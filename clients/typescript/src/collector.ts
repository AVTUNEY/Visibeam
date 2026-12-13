import { failure } from './errors.ts';
import { request, type RetryOptions } from './retries.ts';

export type CollectorOptions = RetryOptions & { address: string; site: string; path?: string };

export type ServerEvent = {
  kind?: 'view' | 'event' | 'identify';
  id?: string;
  name?: string;
  url?: string;
  host?: string;
  referrer?: string;
  title?: string;
  language?: string;
  tag?: string;
  visitor?: string;
  properties?: Record<string, unknown>;
  occurredAt?: Date;
  ip?: string;
  userAgent?: string;
};

export type CollectResult = { status: 'stored' | 'ignored' | 'rejected' | 'retry'; code?: string | null; message?: string | null };

export type BatchResult = { received: number; accepted: number; problems: { index: number; statusCode: number; response: CollectResult }[] };

const largestBatch = 500;

export const createCollector = (options: CollectorOptions) => {
  const address = new URL(options.path ?? '/api/collect', options.address).href;
  const payload = ({ occurredAt, ...event }: ServerEvent) => ({
    kind: 'event',
    id: crypto.randomUUID(),
    ...event,
    ...(occurredAt && { at: Math.floor(occurredAt.getTime() / 1000) }),
    site: options.site,
  });
  const post = async <T>(url: string, body: unknown) => {
    const init = { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
    const answer = await request(url, init, true, options);
    if (!answer.ok) {
      throw await failure(answer);
    }

    return (await answer.json()) as T;
  };

  return {
    send: (event: ServerEvent) => post<CollectResult>(address, payload(event)),
    sendAll: async (events: ServerEvent[]): Promise<BatchResult> => {
      const whole: BatchResult = { received: events.length, accepted: 0, problems: [] };
      for (let start = 0; start < events.length; start += largestBatch) {
        const part = await post<BatchResult>(`${address}/batch`, events.slice(start, start + largestBatch).map(payload));
        whole.accepted += part.accepted;
        whole.problems.push(...part.problems.map(problem => ({ ...problem, index: problem.index + start })));
      }

      return whole;
    },
  };
};
