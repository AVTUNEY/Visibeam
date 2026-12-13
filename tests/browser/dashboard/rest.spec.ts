import { readFile } from 'node:fs/promises';
import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, switchTheme, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const chrome = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';
let home = '';

const open = async (page: Page, path: string) => {
  await page.goto(home + path);
  await isLive(page);
};

const dialog = (page: Page) => page.getByRole('dialog');

const suggestions = (page: Page, list: string) => page.locator(`#${list} option`).evaluateAll(options => options.map(option => (option as HTMLOptionElement).value));

const download = async (page: Page, name: string) => {
  const waiting = page.waitForEvent('download');
  await page.getByRole('link', { name, exact: true }).click();
  const file = await waiting;
  return { name: file.suggestedFilename(), lines: (await readFile(await file.path())).toString().trim().split('\r\n') };
};

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Remainder');
  await page.getByLabel('Domain').fill('rest.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  home = new URL(page.url()).pathname;
  const send = async (visitor: number, event: object) => {
    const data = { site: home.split('/')[3], host: 'rest.example', kind: 'view', url: '/', ip: `81.2.69.${visitor}`, userAgent: chrome, ...event };
    await expect(async () => expect((await page.request.post(`${collector}/api/collect`, { data })).ok()).toBe(true)).toPass();
  };
  for (const visitor of [1, 2, 3, 4, 5]) {
    await send(visitor, { url: '/search?q=cups' });
    await send(visitor, { url: '/plans' });
  }
  await send(6, { url: '/search' });
  await send(6, { url: '/about' });
  await send(6, { url: '/search?q=tea', referrer: 'https://news.example/' });
  await send(6, { kind: 'event', name: 'buy', properties: { revenue: 20, currency: 'EUR', size: 'large', seats: 3 } });
  await send(5, { kind: 'event', name: 'look', properties: { size: 'small' } });
  await send(6, { kind: 'identify', visitor: 'ada', properties: { plan: 'pro' } });
  await page.close();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('pages are listed with their query and filtered by a click', async ({ page }) => {
  await open(page, '');
  await page.getByRole('link', { name: 'Pages with query', exact: true }).click();
  await expect(page).toHaveURL(/pages=fullpages/);
  await page.getByRole('link', { name: 'Show all: Pages with query' }).click();
  await expect(page.locator('.data tbody tr').filter({ hasText: '/search?q=cups' })).toContainText('5');
  await page.getByRole('link', { name: '/search?q=cups' }).click();
  await expect(page.locator('.filters')).toContainText('Page with query is /search?q=cups');
  await expect(page.locator('.data tbody tr')).toHaveCount(1);
});

test('a filter takes several values and is changed by its chip', async ({ page }) => {
  await open(page, '');
  await page.getByRole('button', { name: 'Add filter' }).click();
  await page.getByLabel('Value', { exact: true }).fill('/plans');
  await page.getByRole('button', { name: 'Add another value' }).click();
  await expect(page.getByRole('list', { name: 'Chosen values' })).toContainText('/plans');
  await expect(page.getByLabel('Value', { exact: true })).toHaveValue('');
  await page.getByLabel('Value', { exact: true }).fill('/about');
  await expect.poll(() => suggestions(page, 'filter-values')).toEqual(['/about']);
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page).toHaveURL(/f=path:is:%252Fplans,%252Fabout|f=path:is:%2Fplans,%2Fabout|f=path%3Ais/);
  await expect(page.locator('.filters li').first()).toContainText('Page is /plans, /about');
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('6');

  await page.getByRole('button', { name: 'Page is /plans, /about' }).click();
  await expect(page.getByRole('heading', { name: 'Change filter' })).toBeVisible();
  await page.getByRole('button', { name: 'Remove /plans' }).click();
  await expect(dialog(page).getByRole('listitem')).toHaveCount(1);
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('.filters li').first()).toContainText('Page is /about');
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('1');

  await page.getByRole('button', { name: 'Page is /about' }).click();
  await expect(page.getByLabel('Value', { exact: true })).toHaveValue('/about');
  await page.getByLabel('Condition', { exact: true }).selectOption('IsNot');
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('12');
  await page.getByRole('button', { name: 'Page is not /about' }).click();
  await page.getByRole('button', { name: 'Cancel' }).click();
  await page.getByRole('button', { name: 'Add filter' }).click();
  await expect(page.getByRole('heading', { name: 'Add filter' })).toBeVisible();
  await expect(page.getByLabel('Value', { exact: true })).toHaveValue('');
});

test('properties are suggested in filters, cohorts and funnels', async ({ page }) => {
  await open(page, '');
  await page.getByRole('button', { name: 'Add filter' }).click();
  await page.getByLabel('Event property').check();
  await page.getByLabel('Property name').focus();
  await expect.poll(() => suggestions(page, 'filter-property-keys')).toEqual(expect.arrayContaining(['size', 'seats']));
  await page.getByLabel('Property name').fill('seats');
  await expect(page.getByLabel('Type')).toHaveValue('Number');
  await page.getByLabel('Property name').fill('size');
  await expect(page.getByLabel('Type')).toHaveValue('Text');
  await page.getByLabel('Value', { exact: true }).fill('la');
  await expect.poll(() => suggestions(page, 'filter-property-values')).toEqual(['large']);
  await page.getByLabel('Value', { exact: true }).fill('large');
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('.filters li').first()).toContainText('size is large');
  await page.getByRole('button', { name: 'size is large' }).click();
  await expect(page.getByLabel('Property name')).toHaveValue('size');
  await page.getByRole('button', { name: 'Cancel' }).click();

  await open(page, '/audiences?new=cohort');
  await page.getByRole('button', { name: 'Add filter' }).click();
  await page.getByLabel('Visitor property').check();
  await page.getByLabel('Property name').fill('plan');
  await page.getByLabel('Value', { exact: true }).focus();
  await expect.poll(() => suggestions(page, 'filter-property-values')).toEqual(['pro']);

  await open(page, '/funnels?new=funnel');
  const step = page.getByRole('group', { name: 'Step 1' });
  await step.getByLabel('What visitors do').selectOption('Event');
  await step.getByLabel('Event name').fill('look');
  await step.getByRole('button', { name: 'Add a condition' }).click();
  await step.getByLabel('Property name').focus();
  await expect.poll(() => suggestions(page, 'step-1-property-0-keys')).toEqual(['size']);
  await step.getByLabel('Property name').fill('size');
  await step.getByLabel('Value', { exact: true }).focus();
  await expect.poll(() => suggestions(page, 'step-1-property-0-values')).toEqual(['small']);
});

test('records are downloaded as they are filtered', async ({ page }) => {
  await open(page, '/events?kind=events');
  const log = await download(page, 'Download CSV Event log');
  expect(log.name).toMatch(/^rest\.example-events-.*\.csv$/);
  expect(log.lines).toHaveLength(3);
  await open(page, '/events?event=buy');
  const properties = await download(page, 'Download CSV Events with their properties');
  expect(properties.lines[1]).toMatch(/"buy".*"large"/);
  await open(page, '/sessions');
  expect((await download(page, 'Download CSV')).lines).toHaveLength(7);
  await open(page, '/sessions/properties');
  expect((await download(page, 'Download CSV')).lines[1]).toContain('"pro"');
  await open(page, '/revenue');
  expect((await download(page, 'Download CSV')).lines).toContain('"Event","buy",,,"EUR",20,1,');
  expect((await download(page, 'Download CSV Who bought?')).lines[1]).toContain('"ada"');
  await open(page, '/attribution?is=buy');
  expect((await download(page, 'Download CSV')).lines).toEqual([expect.stringContaining('"List"'), '"Referrer","news.example",1']);
});

test('the journey picture says what it leaves out', async ({ page }) => {
  await open(page, '/journeys');
  await expect(page.getByText(/^\d+ weaker moves are not drawn\./)).toBeVisible();
});

test('settings show the first and last recorded event', async ({ page }) => {
  await open(page, '/settings');
  const recorded = page.getByRole('region', { name: 'Recorded data' });
  await expect(recorded.getByText('First event')).toBeVisible();
  await expect(recorded.locator('time')).toHaveCount(2);
});

test('the console sends every kind of event and shows the answers', async ({ page }) => {
  await page.goto('/dev/console');
  await page.getByLabel('Site', { exact: true }).selectOption({ label: await page.locator('#console-site option', { hasText: 'Remainder' }).innerText() });
  await page.getByRole('button', { name: 'Use this site' }).click();
  const rows = page.locator('#console-answers ~ * tbody tr');
  await expect(rows.first()).toContainText('view');
  for (const [button, kind] of [['Event with properties', 'event: console-click'], ['Identify a visitor', 'identify'], ['Revenue', 'event: console-purchase'], ['Error', 'error'], ['Web vitals', 'vitals'], ['Page view', 'view']]) {
    await page.getByRole('button', { name: button, exact: true }).click();
    const row = rows.filter({ hasText: kind }).first();
    await expect(row.locator('td').nth(2)).toHaveText('200');
    await expect(row.locator('td').nth(3)).not.toContainText('ignored');
  }
  expect(await violations(page)).toEqual([]);
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await open(page, '?f=path:is:%252Fplans,%252Fabout');
    await switchTheme(page, theme);
    await page.getByRole('button', { name: /^Page is/ }).click();
    await expect(page.getByRole('heading', { name: 'Change filter' })).toBeVisible();
    expect(await violations(page)).toEqual([]);
    for (const path of ['/settings', '/journeys', '/events', '/lists/fullpages']) {
      await open(page, path);
      expect(await violations(page)).toEqual([]);
    }
  });
}

test('fits every width', async ({ page }) => {
  for (const path of [home, `${home}/settings`, `${home}/funnels?new=funnel`, '/dev/console']) {
    await page.goto(path);
    await isLive(page);
    for (const width of [390, 720, 1080, 1440, 2560]) {
      await page.setViewportSize({ width, height: 900 });
      await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
});
