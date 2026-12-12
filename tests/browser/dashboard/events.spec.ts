import { collector, expect, isLive, owner, test, violations } from './support';

const hostile = '<img src=x onerror=alert(1)>';
const agent = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15';

test.use({ storageState: owner.state });

let report = '';

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Event shop');
  await page.getByLabel('Domain').fill('events.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  report = `${new URL(page.url()).pathname}/events`;
  const send = (event: object) =>
    expect
      .poll(async () => (await page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agent }, data: { site: report.split('/')[3], host: 'events.example', url: '/shop', ...event } })).status())
      .toBe(200);
  await send({ kind: 'view' });
  for (const [price, colour] of [[10, 'red'], [20.5, 'red'], [40, hostile]]) {
    await send({ kind: 'event', name: 'buy', properties: { price, colour, gift: price === 10, tags: ['new', 'sale'], due: '2026-03-10T08:00:00Z', [hostile]: 1 } });
  }
  for (let index = 0; index < 26; index++) {
    await send({ kind: 'event', name: 'scroll' });
  }
  await send({ kind: 'event', name: hostile, properties: { plan: 'pro' } });
  await page.close();
});

test.beforeEach(async ({ page }) => {
  await page.goto(report);
  await expect(page.locator('.readout').filter({ hasText: 'Events' }).first()).toContainText('30', { timeout: 15_000 });
  await isLive(page);
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('an event is chosen, its properties open, and the back button returns', async ({ page }) => {
  await page.getByRole('link', { name: 'buy', exact: true }).first().click();
  await expect(page).toHaveURL(/event=buy/);
  await expect(page.locator('.readout').first()).toContainText('3');
  await expect(page.locator('.filters li')).toHaveCount(0);

  await page.getByRole('link', { name: 'price', exact: true }).click();
  const statistic = (name: string) => page.locator('#values ~ * .readout').filter({ hasText: name });
  await expect(statistic('Sum')).toContainText('70.5');
  await expect(statistic('Median')).toContainText('20.5');
  await expect(statistic('95th percentile')).toContainText('38.05');
  await statistic('Average').click();
  await expect(page).toHaveURL(/statistic=average/);
  await expect(page.locator('#values ~ * .key')).toContainText('Average of price');

  await page.getByRole('link', { name: 'colour', exact: true }).click();
  const red = page.getByRole('row', { name: 'red 2 67%' });
  await red.getByRole('link').click();
  await expect(page).toHaveURL(/value=red/);
  await expect(page.locator('#values ~ * .key')).toContainText('red');
  await page.reload();
  await expect(red.getByRole('link')).toHaveAttribute('aria-current', 'true');

  await page.getByRole('link', { name: 'gift', exact: true }).click();
  await expect(page.getByRole('row', { name: 'No 2 67%' })).toBeVisible();
  await page.getByRole('link', { name: 'due', exact: true }).click();
  await expect(page.getByRole('row', { name: 'Mar 10 2026 3 100%' })).toBeVisible();
  await page.goBack();
  await expect(page).toHaveURL(/property=boolean\.gift/);
  await page.getByRole('link', { name: 'All events' }).click();
  await expect(page).toHaveURL(/\/events$/);
});

test('every event shows its properties as columns', async ({ page }) => {
  await page.goto(`${report}?event=buy`);
  const table = page.getByRole('table', { name: 'Events with their properties' });
  await expect(table.getByRole('row')).toHaveCount(4);
  await expect(table.getByRole('columnheader', { name: 'tags' })).toBeVisible();
  await expect(table.getByRole('row').nth(2)).toContainText('20.5');
  await expect(table.getByRole('row').nth(2)).toContainText('new, sale');
});

test('what visitors send is shown as text', async ({ page }) => {
  await page.goto(`${report}?event=buy&property=text.colour&value=${encodeURIComponent(hostile)}`);
  await expect(page.getByRole('row', { name: `${hostile} 1 33%` })).toBeVisible();
  await expect(page.locator('#values ~ * .plot svg')).toBeVisible();
  await page.locator('#values ~ * .plot').hover({ position: { x: 200, y: 100 } });
  await expect(page.locator('.reading').first()).toBeVisible();
  await page.goto(`${report}?event=${encodeURIComponent(hostile)}`);
  await expect(page.locator('.chosen')).toContainText(hostile);
  await expect(page.locator('img[src="x"]')).toHaveCount(0);
});

test('the log is searched, narrowed and paged', async ({ page }) => {
  const log = page.getByRole('table', { name: 'Event log' });
  const pages = page.getByRole('navigation', { name: 'Event log' });
  await expect(log.getByRole('row')).toHaveCount(26);
  await expect(pages).toContainText('1 to 25 of 31');
  await pages.getByRole('link', { name: 'Next' }).click();
  await expect(pages).toContainText('26 to 31 of 31');
  await expect(page).toHaveURL(/page=2/);
  await page.getByRole('searchbox').fill('SHO');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/search=SHO/);
  await expect(log.getByRole('row')).toHaveCount(2);
  await expect(log).toContainText('Safari');
  await page.getByRole('link', { name: 'Events', exact: true }).last().click();
  await expect(page.getByRole('status')).toHaveText('Nothing matches.');
});

test('filters of the site apply', async ({ page }) => {
  await page.goto(`${report}?f=path:is:/elsewhere`);
  await expect(page.locator('.readout').first()).toContainText('0');
  await expect(page.locator('.filters li').first()).toContainText('/elsewhere');
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', theme.toLowerCase());
    expect(await violations(page)).toEqual([]);
    for (const property of ['number.price', 'text.colour', 'date.due']) {
      await page.goto(`${report}?event=buy&property=${property}`);
      await expect(page.locator('.plot svg').last()).toBeVisible();
      expect(await violations(page)).toEqual([]);
    }
  });
}

test('fits every width', async ({ page }) => {
  for (const address of [report, `${report}?event=buy&property=number.price`]) {
    await page.goto(address);
    for (const width of [390, 720, 1080, 1440, 2560]) {
      await page.setViewportSize({ width, height: 900 });
      expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
});
