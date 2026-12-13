import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, switchTheme, test, violations } from './support';

const hostile = '<img src=x onerror=alert(1)>';
const agents = {
  ada: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15',
  bob: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:143.0) Gecko/20100101 Firefox/143.0',
  eve: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0',
};

test.use({ storageState: owner.state });

let site = '';

const readout = (page: Page, name: string) => page.locator('.readout').filter({ hasText: name });

const open = async (page: Page, path: string) => {
  await page.goto(site + path);
  await isLive(page);
};

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Growth shop');
  await page.getByLabel('Domain').fill('growth.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  site = new URL(page.url()).pathname;
  const send = (visitor: keyof typeof agents, event: object) =>
    expect
      .poll(async () => (await page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agents[visitor] }, data: { site: site.split('/')[3], host: 'growth.example', url: '/', kind: 'view', ...event } })).status())
      .toBe(200);
  const buy = (visitor: keyof typeof agents, name: string, revenue: number | string, currency: string) =>
    send(visitor, { kind: 'event', name, url: '/thanks', properties: { revenue, currency } });
  await send('ada', { url: '/?utm_source=letter&utm_medium=email&utm_campaign=spring', referrer: 'https://mail.example/' });
  await send('ada', { url: '/cups' });
  await buy('ada', 'purchase', 19.99, 'EUR');
  await buy('ada', 'purchase', '0.1', 'eur');
  await buy('ada', hostile, 500, 'USD');
  await send('bob', { url: '/?utm_source=ads&utm_medium=cpc&utm_campaign=spring&gclid=1', referrer: 'https://www.google.com/' });
  await send('bob', { url: '/', referrer: 'https://partner.example/' });
  await buy('bob', 'renewal', 100, 'EUR');
  await send('eve', { url: `/?utm_source=${encodeURIComponent(hostile)}` });
  await page.close();
});

test.beforeEach(async ({ page }) => {
  await page.goto(`${site}/revenue`);
  await expect(readout(page, 'Orders')).toContainText('3', { timeout: 15_000 });
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('campaigns show every headline number by value and by combination', async ({ page }) => {
  await open(page, '/campaigns');
  const rows = page.locator('.data tbody tr');
  await expect(rows).toHaveCount(3);
  await expect(page.locator('img[src="x"]')).toHaveCount(0);
  await page.getByRole('link', { name: 'Campaign and source' }).click();
  await expect(page).toHaveURL(/by=namesource/);
  await expect(rows.filter({ hasText: 'spring' })).toHaveCount(2);
  await expect(rows.filter({ hasText: hostile })).toContainText('not set');
  await page.getByRole('searchbox').fill('LETTER');
  await page.keyboard.press('Enter');
  await expect(rows).toHaveCount(1);
  await page.getByRole('link', { name: 'Source', exact: true }).click();
  await expect(page).toHaveURL(/campaigns$/);
  await expect(rows).toHaveCount(3);
  await page.getByRole('link', { name: 'Bounce rate' }).click();
  await expect(page).toHaveURL(/sort=bounces/);
  await rows.getByRole('link', { name: 'letter' }).click();
  await expect(rows).toHaveCount(1);
  await expect(page.locator('.filters li').first()).toContainText('letter');
  const download = page.waitForEvent('download');
  await page.getByRole('link', { name: 'Download CSV' }).click();
  expect((await download).suggestedFilename()).toContain('growth.example-campaigns');
});

test('revenue stays in one currency and narrows to an event', async ({ page }) => {
  await isLive(page);
  await expect(readout(page, 'Average order')).toContainText('€40.03');
  await expect(readout(page, 'Revenue per visitor')).toContainText('€40.03');
  await page.getByRole('link', { name: 'USD', exact: true }).click();
  await expect(page).toHaveURL(/currency=USD/);
  await expect(readout(page, 'Orders')).toContainText('1');
  await expect(readout(page, 'Average order')).toContainText('$500.00');
  await page.goBack();
  await page.getByRole('link', { name: 'renewal' }).click();
  await expect(page).toHaveURL(/event=renewal/);
  await expect(readout(page, 'Average order')).toContainText('€100.00');
  await page.getByRole('link', { name: 'All events' }).click();
  await readout(page, 'Orders').click();
  await page.getByRole('link', { name: 'Running total' }).click();
  await expect(page.locator('.key')).toContainText('Orders, running total');
  await expect(page.locator('.plot svg')).toBeVisible();
});

test('revenue is split by source, and buyers lead to their sessions', async ({ page }) => {
  await isLive(page);
  await page.getByRole('link', { name: 'Referrer', exact: true }).click();
  await expect(page).toHaveURL(/sources=referrer/);
  await expect(page.getByRole('row', { name: 'google.com €100.00 1 83%' })).toBeVisible();
  await page.getByRole('link', { name: 'google.com' }).click();
  await expect(readout(page, 'Orders')).toContainText('1');
  await page.goBack();
  const buyers = page.getByRole('table', { name: 'Who bought?' });
  await expect(buyers.getByRole('row')).toHaveCount(3);
  await buyers.getByRole('link', { name: 'Orders' }).click();
  await expect(page).toHaveURL(/sort=orders/);
  await expect(buyers.getByRole('row').nth(1)).toContainText('€20.09');
  await page.getByRole('searchbox').fill('firefox');
  await page.keyboard.press('Enter');
  await expect(buyers.getByRole('row')).toHaveCount(2);
  await buyers.getByRole('rowheader').getByRole('link').click();
  await expect(page).toHaveURL(/\/sessions\/[0-9a-f-]{36}/);
  await expect(page.locator('main')).toContainText('renewal');
});

test('attribution explains a goal by first and last click', async ({ page }) => {
  await open(page, '/attribution');
  await page.getByRole('link', { name: 'renewal' }).click();
  await expect(page).toHaveURL(/is=renewal/);
  await expect(page.getByLabel('Event name')).toHaveValue('renewal');
  await expect(page.getByText('Credits the first link')).toBeVisible();
  await expect(page.getByRole('row', { name: 'google.com 1 100%' })).toBeVisible();
  await expect(page.getByRole('row', { name: 'Google Ads 1 100%' })).toBeVisible();
  await page.getByRole('link', { name: 'Last click' }).click();
  await expect(page.getByText('Credits the last link')).toBeVisible();
  await expect(page.getByRole('row', { name: 'partner.example 1 100%' })).toBeVisible();
  await expect(page.getByRole('row', { name: 'Google Ads 1 100%' })).toHaveCount(0);

  await page.getByRole('link', { name: 'A page view' }).click();
  await expect(page).toHaveURL(/goal=page/);
  await page.getByLabel('Page address').pressSequentially('/cu');
  await expect(page.locator('#conversion-values option[value="/cups"]')).toHaveCount(1);
  await page.getByLabel('Page address').fill('/cups');
  await page.getByRole('button', { name: 'Show', exact: true }).click();
  await expect(page).toHaveURL(/is=%2Fcups/);
  await expect(readout(page, 'From a known source')).toContainText('100%');
  await expect(page.getByRole('row', { name: 'mail.example 1 100%' })).toBeVisible();
  await page.reload();
  await expect(page.getByLabel('Page address')).toHaveValue('/cups');
});

const pages = ['/campaigns', '/campaigns?by=sourcemedium', '/revenue', '/revenue?currency=GEL', '/attribution', '/attribution?is=purchase'];

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await switchTheme(page, theme);
    for (const path of pages) {
      await open(page, path);
      await expect(page.locator('.report[aria-busy="false"]')).toBeVisible();
      expect(await violations(page)).toEqual([]);
    }
  });
}

test('fits every width', async ({ page }) => {
  for (const path of pages) {
    await open(page, path);
    for (const width of [390, 720, 1080, 1440, 2560]) {
      await page.setViewportSize({ width, height: 900 });
      await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
});
