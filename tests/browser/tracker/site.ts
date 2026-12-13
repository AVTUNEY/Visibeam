import { test as base, type Page } from '@playwright/test';
import { Collector, Pages } from './server';

export interface Sent {
  id: string;
  kind: string;
  url: string;
  referrer?: string;
  title: string;
  name?: string;
  visitor?: string;
  tag?: string;
  properties?: Record<string, unknown>;
  vitals: Record<string, number>;
  error: Record<string, any>;
}

export class Site {
  readonly collector = new Collector();
  readonly pages = new Pages();

  constructor(private readonly page: Page) {}

  get sent() {
    return this.collector.sent;
  }

  async open(path = '/', attributes = '', body = '', head = '') {
    const script = `<script defer src="${this.collector.address}/beam.js" data-site="site-1" ${attributes}></script>`;
    this.pages.render = current =>
      `<!doctype html><html><head><title>${current}</title>${head}${script}</head><body>${body}</body></html>`.replaceAll(
        '{collector}',
        this.collector.address,
      );
    await this.page.goto(this.pages.address + path);
  }

  urls(kind = 'view') {
    return this.sent.filter(item => item.kind === kind).map(item => item.url.replace(this.pages.address, ''));
  }

  async settle() {
    await this.page.waitForTimeout(500);
  }
}

export const test = base.extend<{ site: Site }>({
  site: async ({ page }, use) => {
    const site = new Site(page);
    await site.collector.start();
    await site.pages.start();
    await use(site);
    site.collector.stop();
    site.pages.stop();
  },
});

export { expect } from '@playwright/test';
