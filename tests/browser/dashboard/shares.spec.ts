import { createServer } from 'node:http';
import type { AddressInfo } from 'node:net';
import type { Browser, Page } from '@playwright/test';
import { collector, expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const agent = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15';
const password = 'password of the share';
let site = '';
let share = '';

const open = async (page: Page, path: string) => {
  await page.goto(path);
  await isLive(page);
};

const stranger = async (browser: Browser, options = {}) => (await browser.newContext({ storageState: { cookies: [], origins: [] }, ...options })).newPage();

const addressOf = async (page: Page, name: string) =>
  new URL((await page.getByRole('listitem').filter({ has: page.getByRole('heading', { name, exact: true }) }).locator('code').first().textContent())!).pathname;

const create = async (page: Page, name: string, fill: () => Promise<void>) => {
  await open(page, `${site}/settings`);
  await page.getByRole('link', { name: 'New shared link' }).click();
  await page.getByLabel('Name', { exact: true }).fill(name);
  await fill();
  await page.getByRole('button', { name: 'Create link' }).click();
  await expect(page.getByRole('heading', { name, exact: true })).toBeVisible();
  return addressOf(page, name);
};

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('the owner chooses what a link shows', async ({ page, request }) => {
  await page.goto('/');
  const workspace = new URL(page.url()).pathname;
  await open(page, `${workspace}/new-site`);
  await page.getByLabel('Site name').fill('Shared shop');
  await page.getByLabel('Domain').fill('shared.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  site = new URL(page.url()).pathname;
  const id = site.split('/').pop();
  for (const [path, name] of [['/', undefined], ['/cups', undefined], ['/cups', 'order']]) {
    const data = { site: id, host: 'shared.example', url: path, kind: name ? 'event' : 'view', name, properties: name ? { colour: 'blue', secret: 'hush' } : undefined };
    await expect.poll(async () => (await request.post(`${collector}/api/collect`, { data, headers: { 'user-agent': agent } })).status()).toBe(200);
  }
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('2', { timeout: 15_000 });

  share = await create(page, 'Investors', async () => {
    await page.getByLabel('Overview', { exact: true }).uncheck();
    await page.getByRole('button', { name: 'Create link' }).click();
    await expect(page.getByText('Choose at least one report.')).toBeVisible();
    await page.getByLabel('Overview', { exact: true }).check();
    await page.getByLabel('Events', { exact: true }).check();
    await page.getByLabel('colour', { exact: true }).check();
    expect(await violations(page)).toEqual([]);
  });
  expect(share).toMatch(/^\/s\/[a-z0-9]{28}$/);
});

test('a stranger sees the reports without an account, a cookie or a way out', async ({ browser }) => {
  const page = await stranger(browser);
  const asked: string[] = [];
  page.on('request', sent => asked.push(`${sent.url()} ${sent.headers().referer ?? ''}`));
  await open(page, share);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Shared shop');
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('2');
  await page.getByRole('row', { name: /\/cups/ }).first().getByRole('link').click();
  await expect(page).toHaveURL(/f=path/);
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('1');
  await page.getByRole('link', { name: 'Behaviour' }).click();
  await page.getByRole('link', { name: 'order', exact: true }).click();
  await expect(page.getByRole('table', { name: 'Properties' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'colour' })).toBeVisible();
  await expect(page.getByText('hush')).toHaveCount(0);
  await expect(page.getByText('secret')).toHaveCount(0);
  await page.keyboard.press('ControlOrMeta+k');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  for (const name of ['Settings', 'Sessions', 'Account', 'Download CSV', 'Sites']) {
    await expect(page.getByRole('link', { name, exact: true })).toHaveCount(0);
    await expect(page.getByRole('button', { name, exact: true })).toHaveCount(0);
  }
  expect(await page.context().cookies()).toEqual([]);
  expect(asked.filter(line => line.split(' ')[1].includes('/s/'))).toEqual([]);
  expect((await page.request.get(`${share}/sessions`)).status()).toBe(404);
  expect((await page.request.get(`${share}/revenue`)).status()).toBe(404);
  await page.context().close();
});

test('a password is asked once', async ({ page, browser }) => {
  const protectedShare = await create(page, 'With password', async () => {
    await page.getByLabel('Password', { exact: true }).fill(password);
    await page.getByLabel('Theme').selectOption('Dark');
    await page.getByLabel('Period').selectOption('7d');
    await page.getByLabel('Visitors may filter').uncheck();
  });
  const visitor = await stranger(browser, { colorScheme: 'light' });
  await visitor.goto(`${protectedShare}`);
  await expect(visitor.getByRole('heading', { name: 'Enter the password' })).toBeVisible();
  expect(await violations(visitor)).toEqual([]);
  await visitor.getByLabel('Password').fill('not the password');
  await visitor.getByRole('button', { name: 'Open' }).click();
  await expect(visitor.getByText('The password is not correct.')).toBeVisible();
  await visitor.getByLabel('Password').fill(password);
  await visitor.keyboard.press('Enter');
  await isLive(visitor);
  await expect(visitor.getByRole('heading', { level: 1 })).toHaveText('Shared shop');
  await expect(visitor.locator('html')).toHaveAttribute('data-theme', 'dark');
  await expect(visitor.getByRole('button', { name: 'Add filter' })).toHaveCount(0);
  await expect(visitor.locator('#period-menu')).toHaveCount(0);
  await visitor.getByRole('link', { name: 'Show all' }).first().click();
  await expect(visitor.getByRole('link', { name: 'Back to overview' })).toBeVisible();
  expect((await visitor.context().cookies()).map(cookie => cookie.name)).toEqual([`share-${protectedShare.split('/').pop()}`]);
  await visitor.context().close();
});

test('a frame works on the listed site only', async ({ page, browser, baseURL }) => {
  const host = createServer((asked, answer) => answer.setHeader('content-type', 'text/html').end(`<!doctype html><title>Blog</title><iframe src="${baseURL}${asked.url}" width="1000" height="800" title="Numbers"></iframe>`));
  await new Promise<void>(resolve => host.listen(0, resolve));
  const port = (host.address() as AddressInfo).port;
  const framed = await create(page, 'For the blog', () => page.getByLabel('Websites that may show it in a frame').fill(`http://localhost:${port}`));
  const visitor = await stranger(browser);
  await visitor.goto(`http://localhost:${port}${framed}`);
  const frame = visitor.frameLocator('iframe');
  await expect(frame.locator('main[data-live]')).toBeVisible();
  await expect(frame.getByRole('heading', { level: 1 })).toHaveText('Shared shop');
  for (const address of [`http://127.0.0.1:${port}${framed}`, `http://localhost:${port}${share}`, `http://localhost:${port}/sign-in`]) {
    await visitor.goto(address);
    await expect(visitor.frameLocator('iframe').locator('h1')).toHaveCount(0);
  }
  await visitor.context().close();
  await new Promise(resolve => host.close(resolve));
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`shared pages meet WCAG 2.2 AA and fit in the ${colorScheme} theme`, async ({ browser, page }) => {
    const visitor = await stranger(browser, { colorScheme });
    for (const path of [share, `${share}/events?event=order`, `${share}/lists/pages`]) {
      await open(visitor, path);
      expect(await violations(visitor)).toEqual([]);
      for (const width of [390, 1080, 2560]) {
        await visitor.setViewportSize({ width, height: 900 });
        await expect.poll(() => visitor.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
    await visitor.context().close();
    await page.emulateMedia({ colorScheme });
    for (const path of [`${site}/settings`, `${site}/settings?share=new`]) {
      await open(page, path);
      expect(await violations(page)).toEqual([]);
      for (const width of [390, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
  });
}

test('switching a link off ends pages that are open', async ({ page, browser }) => {
  const visitor = await stranger(browser);
  await open(visitor, share);
  await expect(visitor.getByRole('heading', { level: 1 })).toHaveText('Shared shop');
  await open(page, `${site}/settings`);
  await page.getByRole('button', { name: 'Switch off Investors' }).click();
  await expect(visitor.getByRole('heading', { name: 'This link does not work' })).toBeVisible({ timeout: 3_000 });
  await expect(page.getByText('Switched off')).toBeVisible();
  await page.getByRole('button', { name: 'Switch on Investors' }).click();
  await expect(page.getByRole('button', { name: 'Switch off Investors' })).toBeVisible();
  await open(visitor, share);
  await page.getByRole('button', { name: 'Delete Investors' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Investors', exact: true })).toHaveCount(0);
  await expect(visitor.getByRole('heading', { name: 'This link does not work' })).toBeVisible({ timeout: 3_000 });
  await visitor.context().close();
});

test('a board is shared with its numbers, without its reports, and closes at once', async ({ page, browser }) => {
  const workspace = site.split('/').slice(0, 3).join('/');
  await open(page, `${workspace}/boards/new`);
  await page.getByLabel('Name', { exact: true }).fill('Weekly numbers');
  await page.getByRole('button', { name: 'Create board' }).click();
  await expect(page.getByRole('heading', { name: 'Edit Weekly numbers' })).toBeVisible();
  await isLive(page);
  const form = page.getByRole('dialog');
  for (const kind of ['Key figures', 'List']) {
    await page.getByRole('button', { name: 'Add part' }).click();
    await form.getByLabel('What it shows').selectOption({ label: kind });
    await form.getByLabel('Site, link or pixel').selectOption({ label: 'Shared shop' });
    if (kind === 'List') {
      await form.getByLabel('List of').selectOption({ label: 'Pages' });
    }
    await form.getByRole('button', { name: 'Add to board' }).click();
    await expect(page.locator('main h2').filter({ hasText: kind === 'List' ? 'Pages' : kind })).toBeVisible();
  }
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await page.getByRole('link', { name: 'Shared links' }).click();
  await page.getByRole('link', { name: 'New shared link' }).click();
  await expect(page.getByText('What it shows')).toHaveCount(0);
  await page.getByLabel('Name', { exact: true }).fill('Everybody');
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Create link' }).click();
  await expect(page.getByRole('heading', { name: 'Everybody', exact: true })).toBeVisible();
  const address = await addressOf(page, 'Everybody');

  const visitor = await stranger(browser);
  await open(visitor, address);
  await expect(visitor.getByRole('heading', { level: 1 })).toHaveText('Weekly numbers');
  await expect(visitor.locator('.readout').filter({ hasText: 'Page views' })).toContainText('2');
  await expect(visitor.getByRole('row', { name: /\/cups/ })).toBeVisible();
  await expect(visitor.locator('main a[href*="/w/"], main h2 a, main table a')).toHaveCount(0);
  await visitor.getByRole('button', { name: /^Period/ }).click();
  await visitor.getByRole('menuitemradio', { name: 'Yesterday' }).click();
  await expect(visitor.locator('.readout').filter({ hasText: 'Page views' })).toContainText('0');
  expect(await visitor.context().cookies()).toEqual([]);
  for (const colorScheme of ['light', 'dark'] as const) {
    await visitor.emulateMedia({ colorScheme });
    await open(visitor, address);
    await expect(visitor.getByRole('row', { name: /\/cups/ })).toBeVisible();
    expect(await violations(visitor)).toEqual([]);
    for (const width of [390, 1080, 2560]) {
      await visitor.setViewportSize({ width, height: 900 });
      await expect.poll(() => visitor.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
  await page.getByRole('button', { name: 'Switch off Everybody' }).click();
  await expect(visitor.getByRole('heading', { name: 'This link does not work' })).toBeVisible({ timeout: 3_000 });
  await visitor.context().close();
});
