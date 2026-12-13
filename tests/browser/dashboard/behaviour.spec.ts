import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, switchTheme, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const hostile = '<img src=x onerror=alert(1)>';
const agents = [
  'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15',
  'Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:143.0) Gecko/20100101 Firefox/143.0',
];
let home = '';

const open = async (page: Page, path: string) => {
  await page.goto(home + path);
  await isLive(page);
};

const readout = (page: Page, name: string) => page.locator('.readout').filter({ hasText: name });

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Pottery');
  await page.getByLabel('Domain').fill('pottery.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  home = new URL(page.url()).pathname;
  const send = (agent: string, event: object) =>
    expect
      .poll(async () => (await page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agent }, data: { site: home.split('/')[3], host: 'pottery.example', kind: 'view', url: '/', ...event } })).status())
      .toBe(200);
  for (const agent of agents) {
    await send(agent, { url: '/' });
    await send(agent, { url: '/cups/blue' });
  }
  await send(agents[0], { kind: 'event', name: 'order', url: '/cups/blue', properties: { price: 40 } });
  await send(agents[1], { url: `/${encodeURIComponent(hostile)}` });
  await page.close();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a goal is created, read, renamed and deleted', async ({ page }) => {
  await open(page, '/goals');
  await page.getByRole('link', { name: 'New goal' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Order');
  await page.getByLabel('Page', { exact: true }).fill('cups');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Start with / or a star.')).toBeVisible();
  await page.getByLabel('What visitors do').selectOption('Event');
  await page.getByLabel('Event name').fill('order');
  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page).toHaveURL(/goals\?id=/);
  await expect(readout(page, 'Conversion rate')).toContainText('50.0%');
  await expect(readout(page, 'Converted')).toContainText('1');
  await readout(page, 'Visitors').click();
  await expect(page).toHaveURL(/show=entered/);
  await expect(page.locator('.key')).toContainText('Visitors');
  await page.getByRole('navigation', { name: 'Split by' }).getByRole('link', { name: 'Browser' }).click();
  await expect(page.getByRole('row', { name: /Safari/ })).toContainText('100.0%');
  await expect(page.getByRole('row', { name: /Firefox/ })).toContainText('0.0%');

  await page.getByRole('link', { name: 'Edit Order' }).click();
  await expect(page.getByLabel('Event name')).toHaveValue('order');
  await page.getByLabel('Name', { exact: true }).fill(hostile);
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('heading', { name: hostile })).toBeVisible();
  await page.getByRole('link', { name: 'All goals' }).click();
  await expect(page.getByRole('row', { name: /onerror/ })).toContainText('Did order');
  await expect(page.locator('img[src="x"]')).toHaveCount(0);
  await page.getByRole('row', { name: /onerror/ }).getByRole('link', { name: /^Edit/ }).click();
  await page.getByRole('button', { name: 'Delete', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'No goals yet' })).toBeVisible();
});

test('a funnel shows where visitors leave', async ({ page }) => {
  await open(page, '/funnels');
  await page.getByRole('link', { name: 'New funnel' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Buying');
  const step = (number: number) => page.getByRole('group', { name: `Step ${number}` });
  await step(1).getByLabel('Page', { exact: true }).fill('/cups/*');
  await step(2).getByLabel('Page', { exact: true }).fill('/');
  await page.getByRole('button', { name: 'Move step 2 up' }).click();
  await expect(step(1).getByLabel('Page', { exact: true })).toHaveValue('/');
  await page.getByRole('button', { name: 'Add a step' }).click();
  await step(3).getByLabel('What visitors do').selectOption('Event');
  await step(3).getByLabel('Event name').fill('order');
  await step(3).getByRole('button', { name: 'Add a condition' }).click();
  await step(3).getByLabel('Property name').fill('price');
  await step(3).getByLabel('Type').selectOption('Number');
  await step(3).getByLabel('Condition', { exact: true }).selectOption('Above');
  await step(3).getByLabel('Value', { exact: true }).fill('30');
  await page.getByLabel('Time between two steps, at most').fill('2');
  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page).toHaveURL(/funnels\?id=/);
  await expect(page.getByText('up to 2 h between steps')).toBeVisible();
  const steps = page.getByRole('list', { name: 'Steps of Buying' }).getByRole('listitem');
  await expect(steps).toHaveCount(3);
  await expect(steps.nth(1)).toContainText('Nobody left');
  await expect(steps.nth(2)).toContainText('1 left (50%)');
  await expect(steps.nth(2)).toContainText('price is above 30');
  await page.getByRole('link', { name: 'Edit Buying' }).click();
  await step(3).getByLabel('Value', { exact: true }).fill('300');
  await page.getByLabel('Each step must be the very next thing a visitor does').check();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(steps.nth(2)).toContainText('2 left (100%)');
  await page.getByRole('link', { name: 'All funnels' }).click();
  await expect(page.getByRole('row', { name: /Buying/ })).toContainText('0.0%');
});

test('a step of a journey is followed', async ({ page }) => {
  await open(page, '/journeys');
  const picture = page.getByRole('region', { name: 'Which ways do visitors take?' }).last();
  await picture.getByRole('link', { name: /^order 1 visits, step 3/ }).click();
  await expect(page).toHaveURL(/follow=3\.event/);
  await expect(page.getByText('Visits with step 3')).toBeVisible();
  await expect(picture.getByRole('link', { name: /^\/cups\/blue 1 visits, step 2/ })).toBeVisible();
  await page.getByRole('link', { name: 'Show all visits' }).click();
  await expect(picture.getByRole('link', { name: /^\/cups\/blue 2 visits, step 2/ })).toBeVisible();
  await page.getByLabel('Ends with').fill('order');
  await page.getByRole('button', { name: 'Apply', exact: true }).first().click();
  await expect(page).toHaveURL(/end=order/);
  await page.getByRole('link', { name: 'Table', exact: true }).click();
  await expect(page.getByRole('table').getByRole('row')).toHaveCount(2);
  await expect(page.getByRole('table').getByRole('row').last()).toContainText('100.0%');
  await page.reload();
  await expect(page.getByLabel('Ends with')).toHaveValue('order');
  await expect(page.locator('img[src="x"]')).toHaveCount(0);
});

test('retention starts with everybody on day 0', async ({ page }) => {
  await open(page, '/retention');
  const row = page.getByRole('table').getByRole('row').nth(1);
  await expect(row.getByRole('cell')).toHaveText(['2', '100%']);
  await page.getByRole('navigation', { name: 'Show' }).getByRole('link', { name: 'Visitors' }).click();
  await expect(page).toHaveURL(/show=visitors/);
  await expect(row.getByRole('cell')).toHaveText(['2', '2']);
});

for (const theme of ['Light', 'Dark']) {
  test(`the pages meet WCAG 2.2 AA and fit in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await open(page, '/funnels');
    await switchTheme(page, theme);
    const funnel = await page.getByRole('link', { name: 'Buying', exact: true }).getAttribute('href');
    for (const path of ['/goals', '/goals?new=1', '/funnels', funnel!.slice(home.length), '/funnels?new=1', '/journeys', '/journeys?view=table&steps=7', '/retention']) {
      await open(page, path);
      await expect(page.locator('h2:visible').first()).toBeVisible();
      expect(await violations(page)).toEqual([]);
      for (const width of [390, 720, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
  });
}
