import { readdirSync, readFileSync } from 'node:fs';
import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, switchTheme, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const day = 86_400_000;
const mail = process.env.Mail__Folder ?? '';
let site = '';

const agent = (index: number) => `Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.${index}.0 Safari/537.36`;

const open = async (page: Page, path: string) => {
  await page.goto(site + path);
  await isLive(page);
};

const letters = () => readdirSync(mail).filter(file => file.endsWith('.eml')).map(file => readFileSync(`${mail}/${file}`, 'utf8'));

const part = (letter: string, type: string) => {
  const body = letter.split(`Content-Type: ${type}`)[1].split('\r\n\r\n')[1];
  return Buffer.from(body.replaceAll('\r\n', ''), 'base64').toString('utf8');
};

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Signal shop');
  await page.getByLabel('Domain').fill('signals.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  site = new URL(page.url()).pathname;
  const send = (index: number, at: number, url: string) =>
    expect
      .poll(async () =>
        (await page.request.post(`${collector}/api/collect`, {
          headers: { 'User-Agent': agent(index) },
          data: { site: site.split('/')[3], host: 'signals.example', url, kind: 'view', at: Math.floor(at / 1000) },
        })).status())
      .toBe(200);
  for (let index = 0; index < 5; index++) {
    await send(index, Date.now() - 9 * day, '/');
  }
  for (let index = 0; index < 30; index++) {
    await send(index, Date.now() - 2 * day, '/offer?utm_source=letter&utm_medium=email&utm_campaign=spring');
  }
  await page.close();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('the overview says what changed, and a row adds its filter', async ({ page }) => {
  await open(page, '?range=7d');
  const why = page.locator('section', { has: page.getByRole('heading', { name: 'What changed?' }) });
  await expect(why).toContainText('Visitors rose by 25 (+500%), from 5 to 30.', { timeout: 15_000 });
  await expect(why).toContainText('Channel “Email” alone changed by +30, more than the whole difference. Other values made up for a part of it.');
  await expect(why.getByRole('row')).toHaveCount(4);
  expect(await violations(page)).toEqual([]);
  await why.getByRole('link', { name: 'spring' }).click();
  await expect(page).toHaveURL(/campaign/i);
  await expect(page.locator('.filters')).toContainText('spring');
  await expect(why).toContainText('The period before has no data to compare with.');
  await page.goto(`${site}?range=7d&compare=none`);
  await isLive(page);
  await expect(why).toHaveCount(0);
});

test('a rule shows when it would have fired, is saved, paused, changed and deleted', async ({ page }) => {
  await open(page, '/alerts');
  await expect(page.getByText('No rules yet.')).toBeVisible();
  await page.getByRole('link', { name: 'New rule' }).click();
  await expect(page.getByText('There is too little history yet')).toBeVisible();
  await page.getByLabel('Alert when it is').selectOption('Above');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await page.getByLabel('Number').fill('20');
  await expect(page.getByText(/This rule would have fired 1 times in [789] days\./)).toBeVisible();
  await expect(page.getByRole('row', { name: /30 limit 20/ })).toBeVisible();
  await page.mouse.move(0, 0);
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page.getByRole('heading', { name: 'Visitors above 20 in a day' })).toBeVisible();
  await page.getByRole('button', { name: 'Pause Visitors above 20 in a day' }).click();
  await expect(page.getByText('Paused', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Resume Visitors above 20 in a day' }).click();
  await expect(page.getByText('Paused', { exact: true })).toHaveCount(0);
  await page.getByRole('link', { name: 'Edit Visitors above 20 in a day' }).click();
  await page.getByLabel('Watch').selectOption('Event');
  await page.getByLabel('Name of the event').fill('signup');
  await page.getByLabel('Counted over').selectOption('Hour');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await page.getByRole('link', { name: 'Edit Event “signup” above 20 in an hour' }).click();
  await page.getByRole('button', { name: 'Delete' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Delete' }).click();
  await expect(page.getByText('No rules yet.')).toBeVisible();
});

test('a report is planned, previewed, sent and ended by its link', async ({ page, browser }) => {
  await open(page, '/reports');
  await page.getByRole('button', { name: 'Account' }).click();
  await page.getByRole('button', { name: 'ქართული' }).click();
  await expect(page.locator('html')).toHaveAttribute('lang', 'ka');
  await open(page, '/reports?edit=new');
  await expect(page.locator('fieldset .person')).toContainText('ქართული');
  await page.locator('[popovertarget="account"]').click();
  await page.getByRole('button', { name: 'English' }).click();
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await open(page, '/reports');
  await page.getByRole('link', { name: 'New email report' }).click();
  await expect(page.locator('fieldset .person')).toContainText('English');
  await page.getByLabel('How often').selectOption('Monthly');
  await page.getByLabel('How often').selectOption('Weekly');
  await page.getByRole('checkbox', { name: 'Test Owner' }).uncheck();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Choose at least one person.')).toBeVisible();
  await page.getByRole('checkbox', { name: 'Test Owner' }).check();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText(/Every Monday at 8 AM, Asia\/Tbilisi\. Next:/)).toBeVisible();

  const [preview] = await Promise.all([page.waitForEvent('popup'), page.getByRole('link', { name: 'Preview Weekly summary' }).click()]);
  await expect(preview.getByRole('heading', { name: 'Signal shop: your week' })).toBeVisible();
  expect(await violations(preview)).toEqual([]);
  await preview.close();

  await page.getByRole('button', { name: 'Send now: Weekly summary' }).click();
  await expect(page.getByText('Sent.', { exact: true })).toBeVisible();
  await expect(page.getByRole('row', { name: /By hand 1/ })).toBeVisible();
  const letter = letters().find(text => part(text, 'text/plain').startsWith('Signal shop: your week'))!;
  expect(part(letter, 'text/html')).toContain('<h1');
  const link = /List-Unsubscribe: <(.+)>/.exec(letter)![1];

  const elsewhere = await browser.newContext();
  const stranger = await elsewhere.newPage();
  await stranger.goto(link);
  await stranger.getByRole('button', { name: 'Unsubscribe' }).click();
  await expect(stranger.getByRole('heading', { name: 'You are unsubscribed' })).toBeVisible();
  expect(await violations(stranger)).toEqual([]);
  await elsewhere.close();
  await page.getByRole('button', { name: 'Send now: Weekly summary' }).click();
  await expect(page.getByText('Nobody is left to send it to. Edit the report to add recipients.')).toBeVisible();
});

for (const theme of ['Light', 'Dark']) {
  test(`the pages meet WCAG 2.2 AA and fit in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await open(page, '');
    await switchTheme(page, theme);
    for (const path of ['?range=7d', '/alerts', '/alerts?edit=new', '/reports', '/reports?edit=new']) {
      await open(page, path);
      await expect(page.locator('.report')).toBeVisible();
      expect(await violations(page)).toEqual([]);
      for (const width of [390, 1080, 2560]) {
        await page.setViewportSize({ width, height: 900 });
        await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
      }
    }
  });
}
