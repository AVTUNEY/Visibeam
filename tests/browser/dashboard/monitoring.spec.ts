import { Pages } from '../tracker/server';
import { collector, expect, isLive, owner, switchTheme, test, violations } from './support';

const hostile = '<img src=x onerror=alert(1)>';
const agent = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';

test.use({ storageState: owner.state });

let home = '';
let site = '';

test.beforeAll(async ({ browser }) => {
  const context = await browser.newContext({ storageState: owner.state });
  const page = await context.newPage();
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Watched shop');
  await page.getByLabel('Domain').fill('watched.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  home = new URL(page.url()).pathname;
  site = home.split('/')[3];
  const send = (event: object) =>
    expect
      .poll(async () => (await page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agent }, data: { site, host: 'watched.example', url: '/', ...event } })).status())
      .toBe(200);
  await send({ kind: 'view' });
  await page.goto(`${home}/vitals`);
  await expect(page.getByRole('heading', { name: 'No measurements in this period' })).toBeVisible();
  expect(await violations(page)).toEqual([]);
  await page.goto(`${home}/errors`);
  await expect(page.getByRole('heading', { name: 'No errors in this period' })).toBeVisible();
  await page.getByRole('link', { name: 'Show the tracking code' }).click();
  await expect(page.getByText('data-errors="true"')).toBeVisible();

  for (const [url, lcp, cls] of [['/', 1000, 0.05], ['/', 2000, 0.05], ['/slow', 5000, 0.3]]) {
    await send({ kind: 'vitals', url, title: url, vitals: { lcp, inp: 120, cls, fcp: 900, ttfb: 200 } });
  }
  const stack = (name: string) => `TypeError: x\n    at ${name} (https://watched.example/app.js:12:34)`;
  for (const release of ['1.0', '1.0', '2.0']) {
    await send({ kind: 'error', url: '/pay', error: { name: 'TypeError', message: 'No total', stack: stack('pay'), release, environment: 'production', tags: { area: 'cart', [hostile]: hostile } } });
  }
  await send({ kind: 'error', error: { name: 'Error', message: hostile, stack: stack(hostile), handled: true } });
  await context.close();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('web vitals show their percentiles, rating and the slow pages', async ({ page }) => {
  await page.goto(`${home}/vitals`);
  const readout = (name: string) => page.locator('.readout').filter({ hasText: name });
  await expect(readout('LCP')).toContainText('3.5 s');
  await expect(readout('LCP')).toContainText('Needs work');
  await expect(readout('INP')).toContainText('Good');
  const all = page.getByRole('table', { name: 'All measures' });
  await expect(all.getByRole('row', { name: /LCP/ })).toContainText(/3\.5 s\s*Needs work\s*2 s\s*4\.7 s\s*3/);

  await readout('CLS').click();
  await expect(page).toHaveURL(/vital=cls/);
  await expect(page.getByText('Good up to 0.1, poor above 0.25.')).toBeVisible();
  await page.getByRole('link', { name: 'Median', exact: true }).click();
  await expect(page.locator('.key')).toContainText('Median of CLS');
  const where = page.getByRole('table', { name: 'Where CLS is slow or fast' });
  await expect(where.getByRole('row').nth(1)).toContainText('/slow');
  await page.getByRole('link', { name: 'Most viewed first' }).click();
  await expect(where.getByRole('row').nth(1)).not.toContainText('/slow');
  await page.getByRole('link', { name: 'Browser', exact: true }).click();
  await expect(where).toContainText('Chrome');
  await page.goto(`${home}/vitals`);
  await page.getByRole('link', { name: '/slow', exact: true }).click();
  await expect(page.locator('.filters li').first()).toContainText('/slow');
  await expect(readout('LCP')).toContainText('5 s');
  await expect(readout('LCP')).toContainText('Poor');
});

test('issues are found by status, release and words', async ({ page }) => {
  await page.goto(`${home}/errors`);
  const issues = page.getByRole('table', { name: 'What is broken' });
  await expect(page.locator('.readout').first()).toContainText('4');
  await expect(issues.getByRole('row')).toHaveCount(3);
  await isLive(page);
  await page.getByLabel('Release').selectOption('2.0');
  await expect(page).toHaveURL(/release=2\.0/);
  await expect(issues.getByRole('row')).toHaveCount(2);
  await expect(page.locator('.readout').first()).toContainText('1');
  await page.getByLabel('Release').selectOption('');
  await page.getByRole('searchbox', { name: 'Search errors' }).fill('onerror');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/q=onerror/);
  await expect(issues.getByRole('link', { name: `Error: ${hostile}` })).toBeVisible();
  await page.goto(`${home}/errors?status=resolved&q=total`);
  await expect(page.locator('#content').getByText('Nothing matches.')).toBeVisible();
  await page.goto(`${home}/errors`);
  await issues.getByRole('link', { name: 'Times' }).click();
  await expect(page).toHaveURL(/sort=times/);
  await expect(issues.getByRole('row').nth(1)).toContainText('No total');
});

test('an issue shows where it happened, is resolved, and opens again when it returns', async ({ page }) => {
  await page.goto(`${home}/errors`);
  await page.getByRole('link', { name: 'TypeError: No total' }).click();
  await expect(page.getByRole('heading', { name: 'TypeError' })).toBeVisible();
  await expect(page.locator('.frames li')).toContainText('https://watched.example/app.js:12:34');
  await expect(page.locator('.facts').nth(1)).toContainText(hostile);
  const times = page.getByRole('table', { name: 'Every time it happened' });
  await expect(times.getByRole('row')).toHaveCount(4);
  await times.getByRole('link').last().click();
  await expect(page).toHaveURL(/occurrence=/);
  await expect(page.locator('.facts').first()).toContainText('1.0');

  await isLive(page);
  await page.getByRole('button', { name: 'Resolve' }).click();
  await expect(page.locator('.status')).toContainText('Resolved');
  const again = { site, kind: 'error', host: 'watched.example', url: '/pay', error: { name: 'TypeError', message: 'No total', stack: 'TypeError: x\n    at pay (https://watched.example/app.js:99:1)' } };
  await page.waitForTimeout(50);
  expect((await page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agent }, data: again })).status()).toBe(200);
  await page.reload();
  await expect(page.locator('.status')).toContainText('Returned');
  await expect(times.getByRole('row')).toHaveCount(5);
  await isLive(page);
  await page.getByRole('button', { name: 'Ignore' }).click();
  await expect(page.locator('.status')).toContainText('Ignored');
  await page.getByRole('button', { name: 'Open again' }).click();
  await expect(page.locator('.status')).toContainText('Unresolved');
  await page.locator('.facts').first().getByRole('link').click();
  await expect(page.getByRole('link', { name: 'All sessions' })).toBeVisible();
});

test('a real page reports its vitals and errors', async ({ page, playwright }) => {
  const shop = new Pages();
  shop.render = () =>
    `<!doctype html><title>Real</title><script defer src="${collector}/beam.js" data-site="${site}" data-vitals="true" data-errors="true" data-release="3.0"></script><h1 style="font-size:90px">Real page</h1>`;
  await shop.start();
  const browser = await playwright.chromium.launch({ args: [`--user-agent=${agent}`] });
  const visitor = await browser.newPage();
  await visitor.goto(`${shop.address}/real`);
  await visitor.waitForTimeout(700);
  await visitor.evaluate(() => void setTimeout(() => { throw new Error('Really broken for ada@mail.example'); }));
  await visitor.waitForTimeout(500);
  await visitor.goto(`${shop.address}/next`);
  await visitor.waitForTimeout(300);
  await browser.close();
  await expect(async () => {
    await page.goto(`${home}/errors?release=3.0`);
    await expect(page.getByRole('link', { name: 'Error: Really broken for [email]' })).toBeVisible({ timeout: 1000 });
    await page.goto(`${home}/vitals?f=path:is:/real`);
    await expect(page.locator('.readout').filter({ hasText: 'TTFB' })).toContainText('Good', { timeout: 1000 });
  }).toPass();
  shop.stop();
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await page.goto(`${home}/vitals`);
    await switchTheme(page, theme);
    await expect(page.locator('.plot svg').first()).toBeVisible();
    expect(await violations(page)).toEqual([]);
    await page.goto(`${home}/errors`);
    await expect(page.locator('.plot svg').first()).toBeVisible();
    expect(await violations(page)).toEqual([]);
    await page.getByRole('link', { name: 'TypeError: No total' }).click();
    await page.getByText('As it was reported').click();
    expect(await violations(page)).toEqual([]);
  });
}

test('fits every width', async ({ page }) => {
  await page.goto(`${home}/errors`);
  const issue = await page.getByRole('link', { name: `Error: ${hostile}` }).getAttribute('href');
  for (const address of [`${home}/vitals`, `${home}/errors`, issue!]) {
    await page.goto(address);
    for (const width of [390, 720, 1080, 1440, 2560]) {
      await page.setViewportSize({ width, height: 900 });
      await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
});
