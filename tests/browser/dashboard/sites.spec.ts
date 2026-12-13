import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const note = '<img src=x onerror="document.title=1"> Sale & launch';
let home = '';

const send = async (page: Page, site: string, payload: object) => {
  const deliver = async () => {
    const answer = await page.request.post(`${collector}/api/collect`, {
      headers: { 'user-agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36' },
      data: { site, host: 'garden.example', url: '/', ...payload },
    });
    return answer.status();
  };
  await expect.poll(deliver, { intervals: [1100] }).toBe(200);
};

const open = async (page: Page, path = '') => {
  await page.goto(home + path);
  await isLive(page);
};

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a new site appears in the list with its visitors', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Garden');
  await page.getByLabel('Domain').fill('garden.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  home = new URL(page.url()).pathname;
  const site = home.split('/').pop()!;
  await send(page, site, { url: '/seeds' });
  await send(page, site, { kind: 'event', name: 'order', url: '/seeds' });
  await page.getByRole('link', { name: 'All sites' }).first().click();
  const row = page.getByRole('row', { name: /Garden/ });
  await expect(row).toContainText('1');
  await expect(row.locator('svg.spark')).toBeVisible();
  expect(await violations(page)).toEqual([]);
});

test('notes are text on the chart and in the list', async ({ page }) => {
  await open(page, '?range=today');
  await page.getByRole('button', { name: 'Add note' }).click();
  await page.getByLabel('Note', { exact: true }).fill(note);
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.locator('.notes li')).toContainText(note);
  const plot = page.locator('.plot');
  await expect(plot.locator('svg')).toBeVisible();
  await plot.hover({ position: { x: 3, y: 100 } });
  await expect(page.locator('.reading-note')).toContainText(note);
  await expect(page.locator('.plot img, .notes img')).toHaveCount(0);
  await page.getByRole('button', { name: /^Edit note:/ }).click();
  await expect(page.getByLabel('Note', { exact: true })).toHaveValue(note);
  await page.getByLabel('Note', { exact: true }).fill('Autumn sale');
  await page.getByLabel('All day').uncheck();
  await page.getByLabel('Time', { exact: true }).fill('00:30');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.locator('.notes li')).toContainText(/00:30|12:30/);
  await expect(page.locator('.notes li')).toContainText('Autumn sale');
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: /^Delete note:/ }).click();
  await page.getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.locator('.notes li')).toHaveCount(0);
});

test('a cohort is created, used, changed and deleted', async ({ page }) => {
  await open(page);
  await page.getByRole('button', { name: 'Segments and cohorts' }).click();
  await page.getByRole('menuitem', { name: 'Manage segments and cohorts' }).click();
  await page.getByRole('link', { name: 'New cohort' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Buyers');
  await page.getByLabel('What they did').selectOption('Event');
  await page.getByLabel('Event name').fill('order');
  await page.getByRole('button', { name: 'Add filter' }).click();
  await page.getByLabel('Value', { exact: true }).fill('/seeds');
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('.filters')).toContainText('/seeds');
  await expect(page.getByLabel('Event name')).toHaveValue('order');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  const row = page.getByRole('row', { name: /Buyers/ });
  await expect(row).toContainText('Did order, Last 30 days, Page is /seeds');
  await expect(row.getByRole('cell').first()).toHaveText('1');
  await row.getByRole('link', { name: 'Buyers', exact: true }).click();
  await expect(page).toHaveURL(/cohort=/);
  await expect(page.locator('.readout').filter({ hasText: 'Visitors' })).toContainText('1');
  await open(page, '/audiences');
  await page.getByRole('link', { name: 'Edit Buyers' }).click();
  await expect(page.locator('.filters')).toContainText('/seeds');
  await page.getByLabel('Event name').fill('refund');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(row.getByRole('cell').first()).toHaveText('0');
  await page.getByRole('link', { name: 'Edit Buyers' }).click();
  await page.getByRole('button', { name: 'Delete', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.getByText('No cohorts yet.')).toBeVisible();
});

test('a segment needs a filter and shows how many it finds', async ({ page }) => {
  await open(page, '/audiences?new=segment');
  await page.getByLabel('Name', { exact: true }).fill('Seeds');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Add at least one filter.')).toBeVisible();
  await page.getByRole('button', { name: 'Add filter' }).click();
  await page.getByLabel('Value', { exact: true }).fill('/seeds');
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('.filters')).toContainText('/seeds');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('row', { name: /Seeds/ }).getByRole('cell').first()).toHaveText('1');
});

for (const theme of ['Light', 'Dark']) {
  test(`the pages meet WCAG 2.2 AA and fit in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await open(page);
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    for (const path of ['/settings', '/audiences', '/audiences?new=cohort', '/audiences?new=segment&f=path:is:%2Fseeds']) {
      await open(page, path);
      await expect(page.locator('section.question').first()).toBeVisible();
      expect(await violations(page)).toEqual([]);
      for (const width of [390, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
  });
}

test('leaving the overview while its charts are still loading breaks nothing', async ({ page }) => {
  await page.route('**/world*.json', async route => {
    await new Promise(done => setTimeout(done, 1500));
    await route.continue();
  });
  await open(page);
  await page.getByRole('link', { name: 'Settings' }).first().click();
  await expect(page.getByLabel('Site name')).toBeVisible();
  await page.waitForTimeout(2000);
  await page.getByRole('textbox', { name: 'Domain' }).fill('garden.example/');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Saved', { exact: true })).toBeVisible();
});

test('settings rename, reset and delete the site', async ({ page }) => {
  await open(page);
  await page.getByRole('link', { name: 'Settings' }).first().click();
  await page.getByLabel('Site name').fill('Green garden');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Saved', { exact: true })).toBeVisible();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Green garden');

  await page.getByRole('button', { name: 'Reset all data' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Type Green garden to confirm').fill('Garden');
  await page.keyboard.press('Enter');
  await expect(dialog.getByText('This is not the name of the site.')).toBeVisible();
  expect(await violations(page)).toEqual([]);
  await dialog.getByLabel('Type Green garden to confirm').fill('Green garden');
  await page.keyboard.press('Enter');
  await expect(page.getByText(/^Data was last reset on/)).toBeVisible({ timeout: 20_000 });
  await open(page);
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();

  await page.keyboard.press('ControlOrMeta+k');
  await page.keyboard.type('settings');
  await page.keyboard.press('Enter');
  await page.getByRole('button', { name: 'Delete site' }).click();
  await dialog.getByLabel('Type Green garden to confirm').fill('Green garden');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { name: 'Sites', exact: true })).toBeVisible();
  await expect(page.getByRole('row', { name: /Green garden/ })).toHaveCount(0);
});
