import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const agent = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';
const logo = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAABgAAAAQCAIAAACDRijCAAAAGUlEQVR4nGNgKHxMHTRq0KhBowaNGkQZAgBkJv4Q0qEFZQAAAABJRU5ErkJggg==', 'base64');
const visitor = 'ada@example.test';
let home = '';
let site = '';

const open = async (page: Page, path: string) => {
  await page.goto(path);
  await isLive(page);
};

const send = async (page: Page, data: object) =>
  (await page.request.post(`${collector}/api/collect`, { headers: { 'user-agent': agent }, data: { site, host: 'plans.example', url: '/', ...data } })).status();

const addSite = async (page: Page, name: string) => {
  await open(page, `${home}/new-site`);
  await page.getByLabel('Site name').fill(name);
  await page.getByLabel('Domain').fill('plans.example');
  await page.getByRole('button', { name: 'Create site' }).click();
};

const choose = async (page: Page, plan: string, ending: string) => {
  await open(page, `${home}/plan`);
  await page.getByRole('link', { name: `Choose ${plan}` }).click();
  await page.getByRole('button', { name: 'Continue to payment' }).click();
  await expect(page.getByText('No money moves.')).toBeVisible();
  await page.getByRole('button', { name: ending }).click();
  await expect(page.getByRole('heading', { name: 'Plan and usage' })).toBeVisible();
};

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a visitor is found, exported and erased', async ({ page }) => {
  await open(page, '/join');
  await page.getByLabel('Workspace name').fill('Plans');
  await page.getByRole('button', { name: 'Create workspace' }).click();
  await expect(page.getByRole('heading', { name: 'No sites yet' })).toBeVisible();
  home = new URL(page.url()).pathname;
  await addSite(page, 'Planned');
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  site = new URL(page.url()).pathname.split('/').pop()!;
  await expect.poll(() => send(page, { kind: 'identify', visitor }), { intervals: [1100] }).toBe(200);

  await open(page, `${home}/${site}/settings`);
  await page.getByRole('link', { name: 'Find a visitor' }).click();
  await page.getByLabel('Visitor id').fill('nobody');
  await page.getByRole('button', { name: 'Find', exact: true }).click();
  await expect(page.getByText('Nothing is stored for this id.')).toBeVisible();
  await page.getByLabel('Visitor id').fill(visitor);
  await page.getByRole('button', { name: 'Find', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'What is stored' })).toBeVisible();
  expect(page.url()).not.toContain('ada');
  expect(await violations(page)).toEqual([]);
  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Download as JSON' }).click();
  expect((await download).suggestedFilename()).toBe('visitor-data.json');
  await page.getByRole('button', { name: 'Erase', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Erase', exact: true }).click();
  await expect(page.getByText(/Erased: 1 sessions/)).toBeVisible();
});

test('a plan limits sites and events until a larger one is chosen', async ({ page }) => {
  test.setTimeout(120_000);
  await choose(page, 'Small', 'Pretend to pay');
  await expect(page.getByRole('heading', { name: 'Your plan: Small' })).toBeVisible();
  await addSite(page, 'Second');
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  await addSite(page, 'Third');
  await expect(page.getByText('The plan of this workspace allows no more sites.')).toBeVisible();

  for (let index = 0; index < 18; index++) {
    expect(await send(page, { url: `/${index}` })).toBe(200);
  }
  await open(page, home);
  await expect(page.getByText(/of this month's events are used/)).toBeVisible();
  for (let index = 0; index < 6; index++) {
    expect(await send(page, { url: `/${index}` })).toBe(200);
  }
  await expect.poll(() => send(page, {}), { timeout: 40_000, intervals: [1000] }).toBe(402);
  await open(page, `${home}/plan`);
  await expect(page.getByText(/^New events are refused/)).toBeVisible();

  await choose(page, 'Open', 'Pretend to pay');
  await expect.poll(() => send(page, {}), { timeout: 40_000, intervals: [1000] }).toBe(200);
});

test('an overdue payment closes the reports and a payment opens them', async ({ page }) => {
  await choose(page, 'Small', 'Pretend to pay');
  await choose(page, 'Open', 'Pretend that the payment fails');
  await expect(page.getByText('The payment is overdue.', { exact: false }).first()).toBeVisible();
  await open(page, `${home}/${site}`);
  await expect(page.getByRole('heading', { name: 'Reports are closed' })).toBeVisible();
  await choose(page, 'Open', 'Pretend to pay');
  await open(page, `${home}/${site}`);
  await expect(page.locator('.readout').first()).toBeVisible();
});

test('logo, colour and domain of the workspace', async ({ page }) => {
  await open(page, `${home}/brand`);
  await page.locator('#logo-file').setInputFiles({ name: 'logo.svg', mimeType: 'image/svg+xml', buffer: Buffer.from('<svg xmlns="http://www.w3.org/2000/svg"/>') });
  await expect(page.getByText('This file cannot be used.')).toBeVisible();
  await page.locator('#logo-file').setInputFiles({ name: 'logo.png', mimeType: 'image/png', buffer: logo });
  await expect(page.getByRole('img', { name: 'Your logo in the dark theme' })).toBeVisible();
  await page.getByLabel('Colour code').fill('#ffe600');
  await expect(page.getByText(/^Adjusted to #/)).toBeVisible();
  await page.locator('form').filter({ has: page.getByLabel('Colour code') }).getByRole('button', { name: 'Save' }).click();
  await expect(page.getByRole('button', { name: 'Use the standard colour' })).toBeVisible();
  await page.getByRole('textbox', { name: 'Custom domain' }).fill('stats.plans.example');
  await page.locator('form').filter({ has: page.getByRole('textbox', { name: 'Custom domain' }) }).getByRole('button', { name: 'Save' }).click();
  await expect(page.getByText('_verify.stats.plans.example')).toBeVisible();

  await open(page, home);
  await expect(page.locator('header img.logo')).toBeVisible();
  const beam = await page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue('--beam').trim());
  expect(beam).toMatch(/^#[0-9a-f]{6}$/);
  expect(['#0071e3', '#2997ff']).not.toContain(beam);
});

test('a site keeps its data for a shorter time after a warning', async ({ page }) => {
  await open(page, `${home}/${site}/settings`);
  await page.getByLabel('Keep data for').selectOption('90 days');
  await page.locator('form').filter({ has: page.getByLabel('Keep data for') }).getByRole('button', { name: 'Change' }).click();
  await page.getByRole('button', { name: 'Change and remove' }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Saved' })).toBeVisible();
  await open(page, `${home}/${site}/settings`);
  await expect(page.getByLabel('Keep data for')).toHaveValue('90');
});

test('an administrator sees the collectors', async ({ page }) => {
  await open(page, '/admin/operations');
  await expect(page.getByRole('heading', { name: 'Collectors' })).toBeVisible();
  await expect(page.getByRole('article')).toContainText('Works');
});

for (const theme of ['Light', 'Dark']) {
  test(`the pages meet WCAG 2.2 AA and fit in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    test.setTimeout(90_000);
    await open(page, '/settings');
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    const paths = [`${home}/plan`, `${home}/plan/choose?plan=small`, `${home}/plan/pay?plan=small`, `${home}/brand`, `${home}/${site}`, `${home}/${site}/settings`, `${home}/${site}/settings/visitors`, '/admin/operations', '/admin/workspaces'];
    for (const path of paths) {
      await open(page, path);
      await expect(page.locator('h1')).toBeVisible();
      expect(await violations(page), path).toEqual([]);
      for (const width of [390, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth), { message: `${path} at ${width}` }).toBeLessThanOrEqual(0);
      }
    }
  });
}
