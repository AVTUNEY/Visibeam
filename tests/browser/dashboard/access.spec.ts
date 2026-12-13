import { createHmac } from 'node:crypto';
import type { Browser, Page } from '@playwright/test';
import { expect, isLive, owner, switchTheme, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const password = 'a password for this person';
const eve = { name: 'Eve Example', email: 'eve@example.test', state: 'test-results/eve.json' };
let key = '';
let backup: string[] = [];
let lastStep = 0;
let visitors = 0;

const letters = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';

const compute = (secret: string, step: number) => {
  const bits = [...secret].map(letter => letters.indexOf(letter).toString(2).padStart(5, '0')).join('');
  const bytes = Buffer.from(bits.match(/.{8}/g)!.map(byte => parseInt(byte, 2)));
  const counter = Buffer.alloc(8);
  counter.writeBigInt64BE(BigInt(step));
  const digest = createHmac('sha1', bytes).update(counter).digest();
  return ((digest.readInt32BE(digest[19] & 15) & 0x7fffffff) % 1_000_000).toString().padStart(6, '0');
};

const nextCode = async () => {
  const now = () => Math.floor(Date.now() / 30_000);
  await expect.poll(() => now() + 1, { timeout: 35_000, intervals: [500] }).toBeGreaterThan(lastStep);
  lastStep = Math.max(lastStep + 1, now());
  return compute(key, lastStep);
};

const stranger = async (browser: Browser, storageState: string | { cookies: []; origins: [] } = { cookies: [], origins: [] }) =>
  (await browser.newContext({ storageState, extraHTTPHeaders: { 'x-forwarded-for': `198.51.100.${++visitors}` } })).newPage();

const enter = async (page: Page, path = '/settings') => {
  await page.goto(`/sign-in?to=${encodeURIComponent(path)}`);
  await page.getByLabel('Email').fill(eve.email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
};

const fits = async (page: Page) => {
  for (const width of [390, 1080, 2560]) {
    await page.setViewportSize({ width, height: 900 });
    await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
  }
};

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a person who must have a second factor sets it up before anything else', async ({ page, browser }) => {
  test.setTimeout(90_000);
  await page.goto('/admin');
  await page.getByLabel('Name', { exact: true }).fill(eve.name);
  await page.getByLabel('Email', { exact: true }).fill(eve.email);
  await page.getByRole('button', { name: 'Add person' }).click();
  const link = (await page.locator('#one-time-link').textContent())!;
  await page.goto('/admin');
  await page.getByRole('button', { name: `Require two-factor sign-in: ${eve.name}` }).click();
  await expect(page.getByRole('row', { name: new RegExp(eve.name) })).toContainText('Must set up two-factor sign-in');

  const other = await stranger(browser);
  await other.goto(link);
  await other.getByLabel('New password').fill(password);
  await other.getByRole('button', { name: 'Save' }).click();
  await enter(other);
  await expect(other.getByRole('heading', { name: 'Two-factor sign-in' })).toBeVisible();
  await expect(other.getByRole('img', { name: 'QR code with the key' })).toBeVisible();
  expect(await violations(other)).toEqual([]);
  await fits(other);
  key = (await other.locator('#second-factor-key').textContent())!.replaceAll(' ', '');
  expect(key).toMatch(/^[A-Z2-7]{32}$/);
  await other.goto('/settings');
  await expect(other).toHaveURL(/\/sign-in\?to=/);

  await enter(other);
  await other.getByLabel('The 6 digits the app shows now').fill('000000');
  await other.getByRole('button', { name: 'Turn on' }).click();
  await expect(other.getByText('This code is not right')).toBeVisible();
  await other.getByLabel('The 6 digits the app shows now').fill(await nextCode());
  await other.getByRole('button', { name: 'Turn on' }).click();
  await expect(other.getByRole('heading', { name: 'Backup codes' })).toBeVisible();
  backup = await other.getByRole('list', { name: 'Backup codes' }).getByRole('listitem').allTextContents();
  expect(new Set(backup).size).toBe(10);
  expect(await violations(other)).toEqual([]);
  await fits(other);
  await other.getByRole('link', { name: 'Continue' }).click();
  await expect(other.getByText('Backup codes left: 10')).toBeVisible();
  await other.context().close();
});

test('signing in asks for a code, and a backup code works once', async ({ browser }) => {
  test.setTimeout(90_000);
  const other = await stranger(browser);
  await enter(other);
  await expect(other.getByLabel('Code from the app, or a backup code')).toBeFocused();
  expect(await violations(other)).toEqual([]);
  await fits(other);
  await other.getByLabel('Code from the app, or a backup code').fill(await nextCode());
  await other.getByRole('button', { name: 'Sign in' }).click();
  await expect(other.getByRole('heading', { name: 'Account settings' })).toBeVisible();
  await other.context().storageState({ path: eve.state });
  await other.context().close();

  const third = await stranger(browser);
  for (const isFirst of [true, false]) {
    await enter(third);
    await third.getByLabel('Code from the app, or a backup code').fill(backup[0].toLowerCase());
    await third.getByRole('button', { name: 'Sign in' }).click();
    await expect(isFirst ? third.getByText('Backup codes left: 9') : third.getByText('This code is not right')).toBeVisible();
    await third.context().clearCookies();
  }
  await third.context().close();
});

test('a key is shown once, opens the API, and stops when revoked', async ({ page, request }) => {
  await page.goto('/settings');
  await page.getByLabel('Name of the key').fill('Nightly export');
  await page.getByRole('group', { name: 'Workspaces' }).getByLabel('Browser tests').check();
  await page.getByRole('button', { name: 'Create key' }).click();
  const secret = (await page.locator('#new-key').textContent())!;
  expect(await violations(page)).toEqual([]);
  const me = () => request.get('/api/v1/me', { headers: { authorization: `Bearer ${secret}` } });
  const answer = await me();
  expect(answer.status()).toBe(200);
  expect((await answer.json()).workspaces.map((item: { name: string }) => item.name)).toEqual(['Browser tests']);

  await page.goto('/settings');
  const row = page.getByRole('row', { name: /Nightly export/ });
  await expect(row).toContainText('Read only');
  await expect(page.getByText(secret)).toHaveCount(0);
  await row.getByRole('button', { name: 'Revoke Nightly export' }).click();
  await expect(row).toHaveCount(0);
  expect((await me()).status()).toBe(401);
});

for (const theme of ['Light', 'Dark']) {
  test(`the second factor meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page, browser }) => {
    test.setTimeout(60_000);
    const other = await stranger(browser, eve.state);
    for (const [visited, path] of [[page, '/settings/two-factor'], [other, '/settings/two-factor'], [page, '/settings']] as const) {
      await visited.goto(path);
      await switchTheme(visited, theme);
      expect(await violations(visited)).toEqual([]);
      await fits(visited);
      await visited.setViewportSize({ width: 1280, height: 720 });
    }
    await other.context().close();
  });
}

test('an administrator resets the second factor and the person sets it up again', async ({ page, browser }) => {
  await page.goto('/admin');
  await isLive(page);
  await page.getByRole('button', { name: `Reset two-factor sign-in of ${eve.name}` }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Reset two-factor' }).click();
  await expect(page.getByRole('row', { name: new RegExp(eve.name) })).toContainText('Must set up two-factor sign-in');

  const other = await stranger(browser, eve.state);
  await other.goto('/settings');
  await expect(other).toHaveURL(/\/sign-in\?to=/);
  await enter(other);
  await expect(other.getByRole('img', { name: 'QR code with the key' })).toBeVisible();
  expect((await other.locator('#second-factor-key').textContent())!.replaceAll(' ', '')).not.toBe(key);
  await other.context().close();
});
