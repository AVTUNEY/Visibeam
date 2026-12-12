import { expect, test } from './site';

test('works when storage is blocked', async ({ site }) => {
  await site.open('/', '', '', `<script>Object.defineProperty(window, 'localStorage', { get() { throw new DOMException('denied', 'SecurityError'); } });</script>`);
  await site.settle();
  expect(site.urls()).toEqual(['/']);
});

test('works on a page whose own scripts fail', async ({ page, site }) => {
  const failures: string[] = [];
  page.on('pageerror', error => failures.push(error.message));
  await site.open('/', '', '<script>missingFunction();</script>', '<script>throw new Error("broken");</script>');
  await page.evaluate(() => history.pushState({}, '', '/a'));
  await site.settle();
  expect(site.urls()).toEqual(['/', '/a']);
  expect(failures).toHaveLength(2);
});

test('repeats a refused event with the same id', async ({ page, site }) => {
  site.collector.statuses = [503, 200];
  await site.open('/');
  await page.waitForTimeout(1600);
  expect(site.sent).toHaveLength(2);
  expect(site.sent[1].id).toBe(site.sent[0].id);
});

test('stops after the collector says the site is unknown', async ({ page, site }) => {
  site.collector.statuses = [404];
  await site.open('/');
  await site.settle();
  await page.evaluate(() => (window as any).beam.track('x'));
  await site.settle();
  expect(site.sent).toHaveLength(1);
});

test('loads once even if the script is included twice', async ({ site }) => {
  await site.open('/', '', '', '<script defer src="{collector}/beam.js" data-site="site-1"></script>');
  await site.settle();
  expect(site.urls()).toEqual(['/']);
});

test('stores nothing in the browser', async ({ page, site, context }) => {
  await site.open('/');
  await site.settle();
  expect(await context.cookies()).toEqual([]);
  expect(await page.evaluate(() => [localStorage.length, sessionStorage.length])).toEqual([0, 0]);
});
