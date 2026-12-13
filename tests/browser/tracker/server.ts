import { readFile } from 'node:fs/promises';
import { createServer, type IncomingMessage, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { gunzipSync } from 'node:zlib';
import type { Sent } from './site';

const readBody = async (request: IncomingMessage) => {
  const parts: Buffer[] = [];
  for await (const chunk of request) {
    parts.push(chunk);
  }
  return Buffer.concat(parts);
};

const unpack = (body: Buffer) => {
  const end = body.indexOf('\n');
  const head = end < 0 ? undefined : JSON.parse(body.subarray(0, end).toString());
  return { head, text: end < 0 ? body.toString() : (head.packed ? gunzipSync(body.subarray(end + 1)) : body.subarray(end + 1)).toString() };
};

export interface Recorded {
  path: string;
  head: Record<string, any>;
  text: string;
  bytes: number;
}

const listen = (server: Server) =>
  new Promise<string>(done => server.listen(0, '127.0.0.1', () => done(`http://127.0.0.1:${(server.address() as AddressInfo).port}`)));

export class Collector {
  sent: Sent[] = [];
  loaded: string[] = [];
  statuses: number[] = [];
  recorded: Recorded[] = [];
  recorder?: object;
  wantsPage = false;
  recordingStatus = 200;
  address = '';

  private readonly server = createServer(async (request, response) => {
    response.setHeader('access-control-allow-origin', '*');
    if (request.method === 'GET') {
      const part = /^\/beam(\.vitals|\.errors|\.recorder)?\.js/.exec(request.url ?? '')?.[1] ?? '';
      this.loaded.push(`beam${part}.js`);
      const script = await readFile(`../../src/Visibeam.Collector/Assets/tracker${part}.js`, 'utf8');
      response.setHeader('content-type', 'text/javascript');
      response.end(script.replaceAll('__GLOBAL__', 'beam').replaceAll('__PATH__', '/api/collect'));
      return;
    }
    const body = await readBody(request);
    const part = /^\/api\/collect\/(\w+)/.exec(request.url ?? '')?.[1];
    if (part) {
      this.recorded.push({ path: part, bytes: body.length, ...unpack(body) });
      response.statusCode = this.recordingStatus;
      response.end(JSON.stringify({ wantsPage: this.wantsPage }));
      return;
    }
    const sent = JSON.parse(body.toString());
    this.sent.push(sent);
    response.statusCode = this.statuses.shift() ?? 200;
    response.end(JSON.stringify(sent.kind === 'view' && this.recorder ? { recorder: { ...this.recorder, pass: `pass-${this.sent.length}` } } : {}));
  });

  async start() {
    this.address = await listen(this.server);
  }

  stop() {
    this.server.closeAllConnections();
    this.server.close();
  }
}

export class Pages {
  address = '';
  render: (path: string) => string = () => '';

  private readonly server = createServer((request, response) => {
    response.setHeader('content-type', 'text/html; charset=utf-8');
    response.end(this.render(new URL(request.url ?? '/', 'http://localhost').pathname));
  });

  async start() {
    this.address = await listen(this.server);
  }

  stop() {
    this.server.closeAllConnections();
    this.server.close();
  }
}
