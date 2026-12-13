import { failure } from './errors.ts';
import { request, type RetryOptions } from './retries.ts';

export type ClientOptions = RetryOptions & { address: string; key: string; signal?: AbortSignal };

type Content = { body?: unknown; query?: Record<string, unknown> };

export type Send = <T>(method: string, path: string, content?: Content) => Promise<T>;

const text = (query: Record<string, unknown> = {}) => {
  const values = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    for (const item of Array.isArray(value) ? value : [value]) {
      if (item !== undefined && item !== null) {
        values.append(name, String(item));
      }
    }
  }

  return values.size === 0 ? '' : `?${values}`;
};

export const connect = (options: ClientOptions): Send => {
  const root = `${options.address.replace(/\/+$/, '')}/api/v1/`;
  return async <T>(method: string, path: string, content: Content = {}) => {
    const headers: Record<string, string> = { Authorization: `Bearer ${options.key}` };
    const init: RequestInit = { method, headers, signal: options.signal ?? null };
    if (content.body !== undefined) {
      headers['Content-Type'] = 'application/json';
      init.body = JSON.stringify(content.body);
    }

    const answer = await request(`${root}${path}${text(content.query)}`, init, method === 'GET', options);
    if (!answer.ok) {
      throw await failure(answer);
    }

    return (answer.status === 204 ? undefined : await answer.json()) as T;
  };
};
