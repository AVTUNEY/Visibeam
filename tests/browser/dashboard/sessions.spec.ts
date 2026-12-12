import type { APIRequestContext, Browser, Page } from '@playwright/test';
import { collector, expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const agents = {
  laptop: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15',
  phone: 'Mozilla/5.0 (Linux; Android 14; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36',
  guest: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:143.0) Gecko/20100101 Firefox/143.0',
};

let address = '';

const send = async (request: APIRequestContext, agent: string, event: object) => {
  const site = address.split('/').pop();
  const data = { site, id: crypto.randomUUID(), host: 'sessions.example', url: '/', screen: '1440x900', language: 'ka-GE', ...event };
  await expect(async () => {
    const response = await request.post(`${collector}/api/collect`, { headers: { 'user-agent': agent }, data });
    expect(response.ok()).toBe(true);
  }).toPass({ timeout: 10_000 });
};

const createSite = async (browser: Browser) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Session site');
  await page.getByLabel('Domain').fill('sessions.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  address = new URL(page.url()).pathname;
  await page.close();
};

const open = async (page: Page, path: string) => {
  await page.goto(`${address}/${path}`);
  await isLive(page);
};

const readout = (page: Page, name: string) => page.locator('.readout').filter({ hasText: name }).locator('.figure');

test.beforeAll(async ({ browser, playwright }) => {
  await createSite(browser);
  const request = await playwright.request.newContext();
  await send(request, agents.laptop, { kind: 'view', url: '/cups', visitor: 'ada', referrer: 'https://www.google.com/' });
  await send(request, agents.laptop, { kind: 'identify', visitor: 'ada', properties: { plan: 'pro', seats: 3 } });
  await send(request, agents.laptop, { kind: 'event', name: 'order', visitor: 'ada', properties: { total: 38.5, items: ['cup', 'plate'] } });
  await send(request, agents.phone, { kind: 'view', url: '/phone', visitor: 'ada' });
  await send(request, agents.guest, { kind: 'view', url: '/guest' });
  await request.dispose();
});

test('sessions are listed, found and opened', async ({ page, problems }) => {
  await expect(async () => {
    await open(page, 'sessions');
    await expect(readout(page, 'Visitors')).toHaveText('3', { timeout: 1000 });
    await expect(page.getByRole('table', { name: 'Sessions' }).getByRole('row')).toHaveCount(4, { timeout: 1000 });
  }).toPass();
  await expect(readout(page, 'Page views')).toHaveText('3');
  await expect(readout(page, 'Events')).toHaveText('1');

  await page.getByLabel('Find a session').fill('firefox');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/find=firefox/);
  await expect(page.getByRole('row', { name: /Firefox/ })).toHaveCount(1);
  await expect(page.getByRole('row', { name: /ada/ })).toHaveCount(0);
  await page.getByLabel('Find a session').fill('phone');
  await page.getByRole('button', { name: 'Find', exact: true }).click();
  await expect(page.getByRole('row', { name: /Chrome, Android/ })).toHaveCount(1);
  await page.getByLabel('Find a session').fill('nobody%');
  await page.keyboard.press('Enter');
  await expect(page.getByText('No session matches “nobody%”.')).toBeVisible();
  await page.getByRole('link', { name: 'Show all' }).click();

  await page.getByRole('row', { name: /Safari, macOS/ }).getByRole('link', { name: 'ada' }).click();
  await expect(page.getByRole('heading', { level: 2, name: 'ada' })).toBeVisible();
  await expect(page.getByText('no IP address is stored anywhere')).toBeVisible();
  await expect(page.locator('.facts')).toContainText('google.com');
  await expect(page.locator('.facts')).toContainText('Georgian');
  await expect(page.locator('.visit li').first()).toContainText('order');
  await page.getByText('Properties: 2').click();
  await expect(page.locator('.visit')).toContainText('cup, plate');
  await expect(page.locator('.visit')).toContainText('38.5');
  await expect(page.locator('dl').last()).toContainText('pro');
  await page.getByRole('table', { name: 'Other sessions of this identity' }).getByRole('link').click();
  await expect(page.locator('.facts')).toContainText('Phone');
  await page.getByRole('link', { name: 'All sessions' }).click();
  await expect(page.getByLabel('Find a session')).toBeVisible();
  expect(problems).toEqual([]);
});

test('visitor properties have values, a table and links to the visitors', async ({ page, problems }) => {
  await open(page, 'sessions');
  await page.getByRole('link', { name: 'Visitor properties' }).click();
  await expect(page).toHaveURL(/sessions\/properties/);
  await page.getByRole('link', { name: 'seats', exact: true }).click();
  await expect(readout(page, 'Sum')).toHaveText('3');
  await page.getByRole('link', { name: 'plan', exact: true }).click();
  await expect(page.getByRole('row', { name: 'pro 1 100%' })).toBeVisible();
  await page.getByRole('table', { name: 'Visitor properties' }).getByRole('link').click();
  await expect(page.getByRole('heading', { level: 2, name: 'ada' })).toBeVisible();
  expect(problems).toEqual([]);
});

test('an unknown session is an unknown page', async ({ page }) => {
  expect((await page.goto(`${address}/sessions/nonsense`))?.status()).toBe(404);
  expect((await page.goto(`${address}/sessions/00000000-0000-4000-8000-000000000000`))?.status()).toBe(404);
  await expect(page.getByRole('heading', { name: 'Nothing here' })).toBeVisible();
});

test('realtime follows new activity and rests in a hidden tab', async ({ page, request, problems }) => {
  test.setTimeout(90_000);
  await open(page, 'realtime');
  await expect(readout(page, 'Page views')).toHaveText('3');
  await expect(page.getByRole('row', { name: /guest/ }).first()).toBeVisible();
  const heading = page.getByRole('heading', { name: 'Latest activity' });
  const before = (await heading.boundingBox())?.y;
  await send(request, agents.guest, { kind: 'view', url: '/just-now' });
  await expect(page.getByRole('row', { name: /just-now/ }).first()).toBeVisible({ timeout: 15_000 });
  await expect(readout(page, 'Page views')).toHaveText('4');
  expect((await heading.boundingBox())?.y).toBe(before);

  const show = (state: string) =>
    page.evaluate(value => {
      Object.defineProperty(document, 'visibilityState', { value, configurable: true });
      document.dispatchEvent(new Event('visibilitychange'));
    }, state);
  await show('hidden');
  await send(request, agents.guest, { kind: 'view', url: '/while-away' });
  await page.waitForTimeout(12_000);
  await expect(page.getByRole('row', { name: /while-away/ })).toHaveCount(0);
  await show('visible');
  await expect(page.getByRole('row', { name: /while-away/ }).first()).toBeVisible({ timeout: 5_000 });

  await page.getByRole('row', { name: /while-away/ }).last().getByRole('link').click();
  await expect(page).toHaveURL(/\/sessions\//);
  await expect(page.locator('.facts')).toContainText('Firefox');
  expect(problems).toEqual([]);
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme and fits every width`, async ({ page }) => {
    await open(page, 'sessions');
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', theme.toLowerCase());
    test.setTimeout(90_000);
    const profile = await page.getByRole('row', { name: /Safari, macOS/ }).getByRole('link').getAttribute('href');
    for (const path of [`${address}/sessions`, `${address}/sessions/properties`, `${address}/realtime`, profile ?? '']) {
      await page.goto(path);
      await page.locator('summary').first().click();
      expect(await violations(page)).toEqual([]);
      for (const width of [390, 720, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
  });
}
