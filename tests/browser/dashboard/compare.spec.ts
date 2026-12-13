import { readFile } from 'node:fs/promises';
import type { Page } from '@playwright/test';
import { collector, expect, owner, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const day = 86_400;
const chrome = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';
const firefox = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:140.0) Gecko/20100101 Firefox/140.0';
let overview = '';

const open = async (page: Page, path: string) => {
  await page.goto(overview + path);
  await expect(page.locator('main[data-live]')).toBeVisible();
};

const search = async (page: Page, text: string) => {
  await page.getByRole('searchbox').fill(text);
  await page.keyboard.press('Enter');
};

const download = async (page: Page) => {
  const waiting = page.waitForEvent('download');
  await page.getByRole('link', { name: 'Download CSV' }).click();
  const file = await waiting;
  return { name: file.suggestedFilename(), content: await readFile(await file.path()) };
};

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Compared shop');
  await page.getByLabel('Domain').fill('compared.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  overview = new URL(page.url()).pathname;
  const site = overview.split('/').pop();
  const now = Math.floor(Date.now() / 1000);
  const send = async (daysAgo: number, visitor: number, url: string, more = {}) => {
    const data = { site, kind: 'view', at: now - daysAgo * day + visitor, ip: `81.2.69.${visitor}`, userAgent: chrome, host: 'compared.example', url, ...more };
    await expect(async () => expect((await page.request.post(`${collector}/api/collect`, { data })).ok()).toBe(true)).toPass();
  };
  await send(40, 1, '/kept');
  await send(40, 2, '/gone');
  for (const visitor of [1, 2, 3]) {
    await send(2, visitor, '/kept', { referrer: 'https://www.google.com/' });
  }
  await send(2, 4, '/new', { userAgent: firefox, tag: '=1+1' });
  for (let index = 0; index < 60; index++) {
    await send(3, 5, `/article/${String(index).padStart(2, '0')}`, { title: `გრძელი სათაური ${String(index).padStart(2, '0')} ${'ქართული '.repeat(50)}` });
  }
  await page.close();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('every list opens in full, and can be searched, sorted and paged', async ({ page }) => {
  await open(page, '');
  await page.getByRole('link', { name: 'Show all: Pages' }).click();
  await expect(page).toHaveURL(/\/lists\/pages$/);
  await expect(page.getByRole('heading', { name: 'Pages', level: 2 })).toBeVisible();
  await expect(page.locator('.data tbody tr').first()).toContainText('/kept');
  await expect(page.locator('.pager')).toContainText('1 to 50 of 62');
  await page.getByRole('link', { name: 'Next' }).click();
  await expect(page.locator('.pager')).toContainText('51 to 62 of 62');
  await expect(page).toHaveURL(/page=2/);
  await page.getByRole('link', { name: 'Page', exact: true }).click();
  await expect(page).toHaveURL(/sort=path$/);
  await expect(page.locator('.data tbody tr').first()).toContainText('/article/00');
  await page.getByRole('link', { name: 'Page', exact: true }).click();
  await expect(page.locator('.data tbody tr').first()).toContainText('/new');
  await search(page, 'kep');
  await expect(page.locator('.data tbody tr')).toHaveCount(1);
  await page.getByRole('link', { name: '/kept' }).click();
  await expect(page.locator('.filters')).toContainText('/kept');
  await search(page, 'nothing like this');
  await expect(page.locator('.list').getByText('Nothing matches.')).toBeVisible();
});

test('lists are found in the command palette', async ({ page }) => {
  await open(page, '');
  await page.keyboard.press('ControlOrMeta+k');
  await page.keyboard.type('referrer brands');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/lists\/referrerbrands/);
  await expect(page.getByRole('row', { name: /Google/ })).toContainText('3');
});

test('breakdown combines up to four fields and narrows by a click', async ({ page }) => {
  await open(page, '/breakdown?f=path:lacks:article');
  for (const [position, chosen] of ['path', 'browser', 'tag', 'device'].entries()) {
    await page.locator(`#by-${position}`).selectOption(chosen);
    await expect(page).toHaveURL(new RegExp(`by=.*${chosen}`));
    await expect(page.locator('.data thead th')).toHaveCount(Math.max(2, position + 1) + 5);
  }
  await expect(page).toHaveURL(/by=path\.browser\.tag\.device/);
  await expect(page.getByRole('row', { name: /\/new/ })).toContainText('Firefox');
  await expect(page.getByRole('row', { name: /\/kept/ })).toContainText('not set');
  await page.getByRole('row', { name: /\/new/ }).getByRole('link', { name: 'Firefox' }).click();
  await expect(page.locator('.data tbody tr')).toHaveCount(1);
  await page.locator('#by-3').selectOption('');
  await expect(page).toHaveURL(/by=path\.browser\.tag$/);
});

test('compare shows both periods and values of only one of them', async ({ page }) => {
  await open(page, '/compare');
  await expect(page.locator('.readout').filter({ hasText: 'Visitors' })).toContainText('was 2');
  await expect(page.locator('.plot svg')).toBeVisible();
  await expect(page.getByRole('row', { name: /\/kept/ })).toContainText('+2');
  await search(page, 'gone');
  await expect(page.locator('.data tbody tr', { hasText: '/gone' })).toContainText('only before');
  await search(page, 'new');
  await expect(page.locator('.data tbody tr', { hasText: '/new' })).toContainText('only now');
  await page.getByLabel('Compare by').selectOption('Browser');
  await expect(page.getByRole('row', { name: /Firefox/ })).toContainText('only now');
  await page.getByRole('button', { name: /^Compare with:/ }).click();
  await page.getByRole('menuitemradio', { name: 'No comparison' }).click();
  await expect(page.getByRole('heading', { name: 'Nothing to compare with' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Download CSV' })).toHaveCount(0);
  await page.locator('.notice').getByRole('link', { name: 'Period before' }).click();
  await expect(page.locator('.readout').first()).toBeVisible();
});

test('downloads follow the view and disarm formulas', async ({ page }) => {
  await open(page, '/lists/tags');
  const tags = await download(page);
  expect(tags.name).toMatch(/^compared\.example-tags-\d{4}-\d\d-\d\d-\d{4}-\d\d-\d\d\.csv$/);
  expect([...tags.content.subarray(0, 3)]).toEqual([0xef, 0xbb, 0xbf]);
  expect(tags.content.toString()).toContain(`"'=1+1",1,1,1,1,1,0`);
  await open(page, '?f=path:is:%2Fnew');
  const all = await download(page);
  expect(all.name).toMatch(/-lists-.*\.zip$/);
  expect(all.content.subarray(0, 2).toString()).toBe('PK');
});

test('a page full of long Georgian titles stays connected', async ({ page }) => {
  await open(page, '/compare?by=title&range=7d');
  await expect(page.locator('.data tbody tr')).toHaveCount(50);
  await search(page, 'გრძელი სათაური 07');
  await expect(page.locator('.data tbody tr')).toHaveCount(1);
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    for (const path of ['/lists/referrers', '/breakdown', '/compare']) {
      await open(page, path);
      await page.getByRole('button', { name: 'Account' }).click();
      await page.getByRole('button', { name: theme, exact: true }).click();
      await expect(page.locator('html')).toHaveAttribute('data-theme', theme.toLowerCase());
      await expect(page.locator('.data tbody tr').first()).toBeVisible();
      expect(await violations(page)).toEqual([]);
    }
  });
}

test('fits every width', async ({ page }) => {
  for (const path of ['/lists/pages', '/breakdown', '/compare']) {
    await open(page, path);
    for (const width of [390, 720, 1080, 1440, 2560]) {
      await page.setViewportSize({ width, height: 900 });
      await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
});
