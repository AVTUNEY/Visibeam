import type { Moment } from './types';

const numberLength = 4;
const idLength = 16;
const pageMoments = 2;
const largestRecording = 150_000_000;

const unpack = async (packed: BlobPart): Promise<string> => new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream('gzip'))).text();

const parse = (text: string): Moment[] => {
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

export const readPage = async (address: string): Promise<Moment[]> => parse(await unpack(await load(address))).slice(0, pageMoments);

export const readRecording = async (address: string): Promise<Moment[]> => {
  const buffer = await load(address);
  const view = new DataView(buffer);
  const pages = new Map<string, Moment[]>();
  let size = 0;
  for (let start = 0; start + numberLength + idLength < buffer.byteLength; ) {
    const length = view.getUint32(start);
    const page = Array.from(new Uint8Array(buffer, start + numberLength, idLength)).join();
    const from = start + numberLength + idLength;
    const moments = pages.get(page) ?? [];
    const text = await unpack(buffer.slice(from, from + length));
    size += text.length;
    if (size > largestRecording) {
      throw new Error('The recording is too large to play.');
    }
    parse(text).forEach(moment => moments.push(moment));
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
