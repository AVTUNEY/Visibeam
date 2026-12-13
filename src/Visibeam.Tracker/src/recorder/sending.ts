import type { Parts } from '../types';

const busy = 503;
const retryDelays = [1000, 5000, 15000];
const quietly = 60_000;

const wait = (time: number) => new Promise(done => setTimeout(done, time));

const pack = async (text: string): Promise<ArrayBuffer | undefined> => {
  if (typeof CompressionStream !== 'function') {
    return undefined;
  }
  return new Response(new Blob([text]).stream().pipeThrough(new CompressionStream('gzip'))).arrayBuffer();
};

export const createDelivery = (parts: Parts) => {
  const post = async (path: string, body: BodyInit, keepalive: boolean): Promise<Response | undefined> => {
    for (let attempt = 0; ; attempt++) {
      try {
        const response = await fetch(`${parts.settings.endpoint}/${path}`, { method: 'POST', body, keepalive, credentials: parts.settings.credentials });
        if (response.status !== busy) {
          return response;
        }
      } catch {
        keepalive = false;
      }
      if (attempt >= retryDelays.length) {
        return undefined;
      }
      await wait(retryDelays[attempt]);
    }
  };

  const content = async (path: string, header: object, moments: object[], isLeaving: boolean) => {
    const text = JSON.stringify(moments);
    const isSmall = text.length < quietly / 2;
    const packed = isLeaving && isSmall ? undefined : await pack(text);
    const head = JSON.stringify({ ...header, now: Date.now(), packed: !!packed });
    return post(path, new Blob([head, '\n', packed ?? text]), isLeaving && (packed?.byteLength ?? text.length) < quietly);
  };

  return { post, content };
};

export type Delivery = ReturnType<typeof createDelivery>;
