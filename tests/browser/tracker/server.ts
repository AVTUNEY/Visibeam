import { readFile } from 'node:fs/promises';
import { createServer, type IncomingMessage, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import type { Sent } from './site';

const readBody = async (request: IncomingMessage) => {
  let body = '';
  for await (const chunk of request) {
    body += chunk;
  }
  return body;
};

const listen = (server: Server) =>
  new Promise<string>(done => server.listen(0, '127.0.0.1', () => done(`http://127.0.0.1:${(server.address() as AddressInfo).port}`)));

export class Collector {
  sent: Sent[] = [];
  loaded: string[] = [];
  statuses: number[] = [];
  address = '';

  private readonly server = createServer(async (request, response) => {
    response.setHeader('access-control-allow-origin', '*');
    if (request.method === 'GET') {
      const part = /^\/beam(\.vitals|\.errors)?\.js/.exec(request.url ?? '')?.[1] ?? '';
      this.loaded.push(`beam${part}.js`);
      const script = await readFile(`../../src/Visibeam.Collector/Assets/tracker${part}.js`, 'utf8');
      response.setHeader('content-type', 'text/javascript');
      response.end(script.replaceAll('__GLOBAL__', 'beam').replaceAll('__PATH__', '/api/collect'));
      return;
    }
    this.sent.push(JSON.parse(await readBody(request)));
    response.statusCode = this.statuses.shift() ?? 200;
    response.end('{}');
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
