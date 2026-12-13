import type { Moment } from './types';

const numberLength = 4;
const idLength = 16;
const pageMoments = 2;

const unpack = async (packed: BlobPart): Promise<Moment[]> => {
  const text = await new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream('gzip'))).text();
  const moments = JSON.parse(text);
  return Array.isArray(moments) ? moments : [];
};

const load = async (address: string): Promise<ArrayBuffer> => {
  const response = await fetch(address, { credentials: 'same-origin' });
  if (!response.ok) {
    throw new Error(String(response.status));
  }
  return response.arrayBuffer();
};

export const readPage = async (address: string): Promise<Moment[]> => (await unpack(await load(address))).slice(0, pageMoments);

export const readRecording = async (address: string): Promise<Moment[]> => {
  const buffer = await load(address);
  const view = new DataView(buffer);
  const pages = new Map<string, Moment[]>();
  for (let start = 0; start + numberLength + idLength < buffer.byteLength; ) {
    const length = view.getUint32(start);
    const page = Array.from(new Uint8Array(buffer, start + numberLength, idLength)).join();
    const from = start + numberLength + idLength;
    const moments = pages.get(page) ?? [];
    moments.push(...(await unpack(buffer.slice(from, from + length))));
    pages.set(page, moments);
    start = from + length;
  }

  const all: Moment[] = [];
  let last = 0;
  for (const moments of pages.values()) {
    moments.sort((left, right) => left.timestamp - right.timestamp);
    const shift = Math.max(0, last - (moments[0]?.timestamp ?? 0) + 1);
    moments.forEach(moment => all.push({ ...moment, timestamp: moment.timestamp + shift }));
    last = all[all.length - 1]?.timestamp ?? last;
  }
  return all;
};
