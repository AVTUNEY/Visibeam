import type { Browser, Page } from '@playwright/test';
import { collector, expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const password = 'another password for tests';
const ada = { name: 'Ada Example', email: 'ada@example.test', state: 'test-results/ada.json' };
let home = '';
let second = '';

const as = async (browser: Browser, state?: string) => (await browser.newContext({ storageState: state ?? { cookies: [], origins: [] } })).newPage();

const open = async (page: Page, path: string) => {
  await page.goto(path);
  await isLive(page);
};

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a new person chooses a password with a link that works once', async ({ page, browser }) => {
  await open(page, '/');
  home = new URL(page.url()).pathname;
  await page.getByRole('button', { name: 'Account' }).click();
  await page.getByRole('link', { name: 'Administration' }).click();
  await page.getByLabel('Name', { exact: true }).fill(ada.name);
  await page.getByLabel('Email', { exact: true }).fill(ada.email);
  await page.getByRole('button', { name: 'Add person' }).click();
  const link = (await page.locator('#one-time-link').textContent())!;

  const other = await as(browser);
  await other.goto(link);
  await other.getByLabel('New password').fill(password);
  expect(await violations(other)).toEqual([]);
  await other.getByRole('button', { name: 'Save' }).click();
  await expect(other.getByText('The password is saved.')).toBeVisible();
  await other.goto(link);
  await expect(other.getByRole('heading', { name: 'This link no longer works' })).toBeVisible();
  await other.goto('/sign-in');
  await other.getByLabel('Email').fill(ada.email);
  await other.getByLabel('Password', { exact: true }).fill(password);
  await other.getByRole('button', { name: 'Sign in' }).click();
  await expect(other.getByLabel('Invitation code')).toBeVisible();
  await other.context().storageState({ path: ada.state });
  await other.context().close();
});

test('an invitation joins, a removal closes the open report', async ({ page, browser }) => {
  test.setTimeout(120_000);
  await open(page, home);
  await page.getByRole('navigation', { name: 'Workspace' }).getByRole('link', { name: 'Members' }).click();
  await page.locator('#invite-role').selectOption('View only');
  await page.getByRole('button', { name: 'Create invitation' }).click();
  const link = (await page.locator('#invitation-link').textContent())!;
  const other = await as(browser, ada.state);
  await other.goto(link);
  await expect(other.getByText('Your role: View only.')).toBeVisible();
  await other.getByRole('button', { name: 'Join workspace' }).click();
  await expect(other.getByRole('heading', { name: 'Sites', exact: true })).toBeVisible();
  await expect(other.getByRole('link', { name: 'Add a site' })).toHaveCount(0);
  await other.getByRole('link', { name: 'Test shop' }).click();
  await expect(other.locator('.readout').first()).toBeVisible();

  await open(page, `${home}/settings`);
  const row = page.getByRole('row', { name: new RegExp(ada.name) });
  await row.getByRole('combobox').selectOption('Member');
  await row.getByRole('button', { name: 'Change role' }).click();
  await expect(page.getByRole('main').getByText('Saved', { exact: true })).toBeVisible();
  await expect(other.getByRole('link', { name: 'Settings' })).toBeVisible({ timeout: 35_000 });
  await row.getByRole('button', { name: `Remove ${ada.name}` }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Remove', exact: true }).click();
  await expect(row).toHaveCount(0);
  await expect(other.getByRole('heading', { name: 'Nothing here' })).toBeVisible({ timeout: 35_000 });
  await other.context().close();
});

test('the last owner cannot leave', async ({ page }) => {
  await open(page, `${home}/settings`);
  await page.getByRole('button', { name: 'Leave workspace' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Leave workspace' }).click();
  await expect(page.getByText('A workspace needs an owner.')).toBeVisible();
});

test('a site moves to a new workspace with its numbers', async ({ page }) => {
  test.setTimeout(90_000);
  await open(page, '/join');
  await page.getByLabel('Workspace name').fill('Second place');
  await page.getByRole('button', { name: 'Create workspace' }).click();
  await expect(page.getByRole('heading', { name: 'No sites yet' })).toBeVisible();
  second = new URL(page.url()).pathname;
  await open(page, `${home}/new-site`);
  await page.getByLabel('Site name').fill('Traveller');
  await page.getByLabel('Domain').fill('travel.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  const site = new URL(page.url()).pathname.split('/').pop()!;
  const send = async (url: string) =>
    (
      await page.request.post(`${collector}/api/collect`, {
        headers: { 'user-agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36' },
        data: { site, host: 'travel.example', url },
      })
    ).status();
  await expect.poll(() => send('/first'), { intervals: [1100] }).toBe(200);
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('1', { timeout: 15_000 });

  await open(page, `${home}/${site}/settings`);
  await page.getByRole('button', { name: 'Move', exact: true }).click();
  await page.getByLabel('To workspace').selectOption('Second place');
  await page.getByRole('dialog').getByRole('button', { name: 'Move', exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`${second}/${site}/settings`));
  expect(await send('/second')).toBe(200);
  await open(page, `${second}/${site}`);
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('2', { timeout: 40_000 });
  expect((await page.request.get(`${home}/${site}`)).status()).toBe(404);
});

test('a personal period and language are used by reports', async ({ page }) => {
  await open(page, '/settings');
  await page.getByLabel('Period that reports open with').selectOption('Last 7 days');
  await page.getByLabel('First day of the week').selectOption('Sunday');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('main').getByText('Saved', { exact: true })).toBeVisible();
  await open(page, home);
  await page.getByRole('link', { name: 'Test shop' }).click();
  await expect(page.getByRole('button', { name: /Period: Last 7 days/ })).toBeVisible();
  await page.getByRole('button', { name: /Period:/ }).click();
  await page.getByRole('menuitemradio', { name: 'Last 30 days' }).click();
  await expect(page.getByRole('button', { name: /Period: Last 30 days/ })).toBeVisible();
  await open(page, '/settings');
  await page.getByLabel('Period that reports open with').selectOption('Last 30 days');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
});

test('the log finds an action and offers it as CSV', async ({ page }) => {
  await open(page, `${home}/log`);
  await page.getByLabel('Action').selectOption('Moved a site to another workspace');
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.getByRole('row', { name: /Traveller/ })).toContainText('Test Owner');
  const download = page.waitForEvent('download');
  await page.getByRole('link', { name: 'Download CSV' }).click();
  expect((await download).suggestedFilename()).toBe('audit-log.csv');
});

for (const theme of ['Light', 'Dark']) {
  test(`the pages meet WCAG 2.2 AA and fit in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    test.setTimeout(90_000);
    await open(page, '/settings');
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    const paths = ['/settings', '/join', '/admin', '/admin/workspaces', '/admin/sites', '/admin/settings', '/admin/log', `${home}/settings`, `${home}/log`, '/forgotten'];
    for (const path of paths) {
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

test('a workspace is deleted after typing its name', async ({ page }) => {
  await open(page, `${second}/settings`);
  await page.getByRole('button', { name: 'Delete workspace' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Type Second place to confirm').fill('second');
  await dialog.getByRole('button', { name: 'Delete workspace' }).click();
  await expect(page.getByText('This is not the name of the workspace.')).toBeVisible();
  await page.getByRole('button', { name: 'Delete workspace' }).click();
  await dialog.getByLabel('Type Second place to confirm').fill('Second place');
  await dialog.getByRole('button', { name: 'Delete workspace' }).click();
  await expect(page.getByRole('heading', { name: 'Account settings' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Second place' })).toHaveCount(0);
});
