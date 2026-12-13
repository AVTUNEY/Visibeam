import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state, permissions: ['clipboard-read', 'clipboard-write'] });
test.describe.configure({ mode: 'serial' });

const agent = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';
const destination = 'https://shop.example/sale?code=1';
const reports: Record<string, string> = {};
let workspace = '';

const visit = async (page: Page, address: string, expected: number) => {
  const headers = { 'user-agent': agent, referer: 'https://news.example/today' };
  const answer = async () => (await page.request.get(address, { headers, maxRedirects: 0 })).status();
  await expect.poll(answer, { intervals: [1100] }).toBe(expected);
};

const open = async (page: Page, path: string) => {
  await page.goto(path);
  await isLive(page);
};

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a link is created, followed and reported', async ({ page }) => {
  await open(page, '/');
  workspace = new URL(page.url()).pathname;
  await page.getByRole('navigation', { name: 'Workspace' }).getByRole('link', { name: 'Links' }).click();
  await expect(page.getByRole('heading', { name: 'No links yet' })).toBeVisible();
  await page.getByRole('link', { name: 'Add a link' }).first().click();
  await page.getByLabel('Name', { exact: true }).fill('Spring letter');
  await page.getByLabel('Destination').fill('ftp://shop.example');
  await page.getByRole('button', { name: 'Create link' }).click();
  await expect(page.getByText('Enter a full address that starts with http or https.')).toBeVisible();
  await expect(page.getByLabel('Name', { exact: true })).toHaveValue('Spring letter');
  expect(await violations(page)).toEqual([]);
  await page.getByLabel('Destination').fill(destination);
  await page.getByRole('button', { name: 'Create link' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first click' })).toBeVisible();
  expect(await violations(page)).toEqual([]);
  reports.link = new URL(page.url()).pathname;
  const address = (await page.locator('#tracked-address').textContent())!;
  expect(address).toMatch(new RegExp(`^${collector}/q/[a-z0-9]{12}$`));

  await visit(page, address, 302);
  await expect(page.getByRole('heading', { name: 'Where do visitors come from?' })).toBeVisible({ timeout: 15_000 });
  await expect(page.locator('.readout').filter({ hasText: 'Clicks' })).toContainText('1');
  await expect(page.getByText('news.example').first()).toBeVisible();
  await expect(page.getByRole('heading', { name: 'What do they look at?' })).toHaveCount(0);
});

test('a chosen name must be free', async ({ page }) => {
  for (const name of ['Poster', 'Second poster']) {
    await open(page, `${workspace}/links/new`);
    await page.getByLabel('Name', { exact: true }).fill(name);
    await page.getByLabel('Destination').fill('shop.example/poster');
    await page.getByLabel('Short name in the address').fill('Poster-2026');
    await page.getByRole('button', { name: 'Create link' }).click();
  }
  await expect(page.getByText('This address is taken. Choose another name.')).toBeVisible();
  await page.getByLabel('Short name in the address').fill('poster-2027');
  await page.getByRole('button', { name: 'Create link' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Second poster');
});

test('a pixel counts every time it is shown', async ({ page }) => {
  await open(page, workspace);
  await page.keyboard.press('ControlOrMeta+k');
  await page.keyboard.type('add a pixel');
  await page.keyboard.press('Enter');
  await page.getByLabel('Name', { exact: true }).fill('Newsletter');
  await page.getByLabel('Short name in the address').fill('newsletter');
  await page.getByRole('button', { name: 'Create pixel' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first view' })).toBeVisible();
  reports.pixel = new URL(page.url()).pathname;
  await expect(page.locator('#tracked-address')).toHaveText(`<img src="${collector}/p/newsletter" width="1" height="1" alt="">`);
  await visit(page, `${collector}/p/newsletter`, 200);
  await visit(page, `${collector}/p/newsletter`, 200);
  await expect(page.locator('.readout').filter({ hasText: 'Views' })).toContainText('2', { timeout: 15_000 });
});

test('the list finds, copies and leads to the report', async ({ page }) => {
  await open(page, `${workspace}/links`);
  const row = page.getByRole('row', { name: /Spring letter/ });
  await expect(row.getByRole('cell').last()).toHaveText('1');
  await expect(row.locator('svg.spark')).toBeVisible();
  await page.getByLabel('Find a link').fill('poster');
  await expect(row).toHaveCount(0);
  await expect(page.getByRole('row', { name: /poster/i })).toHaveCount(2);
  await expect(page).toHaveURL(/q=poster/);
  await page.getByLabel('Find a link').fill('nothing like it');
  await expect(page.getByText('No link matches nothing like it.')).toBeVisible();
  await page.getByLabel('Find a link').fill('');
  await row.getByRole('button', { name: 'Copy the address of Spring letter' }).click();
  await expect(row.getByText('Copied')).toBeVisible();
  expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(await row.locator('code').textContent());
  await row.getByRole('link', { name: 'Spring letter', exact: true }).click();
  await expect(page).toHaveURL(new RegExp(reports.link));
});

test('reports of a link open without errors', async ({ page }) => {
  for (const section of ['', '/events', '/sessions', '/realtime', '/breakdown', '/compare', '/lists/referrers']) {
    await open(page, reports.link + section);
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Spring letter');
    await expect(page.locator('[role=alert]:visible')).toHaveCount(0);
  }
});

for (const theme of ['Light', 'Dark']) {
  test(`the pages meet WCAG 2.2 AA and fit in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await open(page, workspace);
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    for (const path of [`${workspace}/links`, `${workspace}/pixels`, `${workspace}/links/new`, reports.link, `${reports.link}/settings`, `${reports.pixel}/settings`]) {
      await open(page, path);
      await expect(page.locator('h1')).toBeVisible();
      expect(await violations(page)).toEqual([]);
      for (const width of [390, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
  });
}

test('a link is changed and deleted', async ({ page }) => {
  await open(page, `${workspace}/links`);
  await page.getByRole('link', { name: 'Edit Spring letter' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Summer letter');
  await page.getByLabel('Short name in the address').fill('poster-2026');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('This address is taken. Choose another name.')).toBeVisible();
  await page.getByLabel('Short name in the address').fill('summer');
  await page.getByLabel('Destination').fill('https://shop.example/summer');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Saved', { exact: true })).toBeVisible();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Summer letter');
  await visit(page, `${collector}/q/summer`, 302);
  const answer = await page.request.get(`${collector}/q/SUMMER?url=https://evil.example`, { maxRedirects: 0 });
  expect(answer.headers().location).toBe('https://shop.example/summer');

  await page.getByRole('button', { name: 'Delete link' }).click();
  await page.getByRole('dialog').getByLabel('Type Summer letter to confirm').fill('Summer letter');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { name: 'Links', exact: true })).toBeVisible();
  await expect(page.getByRole('row', { name: /Summer letter/ })).toHaveCount(0);
  await expect.poll(async () => (await page.request.get(`${collector}/q/summer`, { maxRedirects: 0 })).status(), { timeout: 25_000 }).toBe(404);
});
