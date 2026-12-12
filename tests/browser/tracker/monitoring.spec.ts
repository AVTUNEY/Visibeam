import { expect, test } from './site';

const heading = '<h1 style="font-size:80px">Large words on the page</h1><button>Press</button>';

const leave = (page: import('@playwright/test').Page) =>
  page.evaluate(() => {
    Object.defineProperty(document, 'visibilityState', { value: 'hidden', configurable: true });
    document.dispatchEvent(new Event('visibilitychange'));
  });

test('loads nothing more unless it is asked to', async ({ page, site }) => {
  await site.open('/', '', heading);
  await page.evaluate(() => (window as any).beam.report(new Error('quiet')));
  await page.evaluate(() => setTimeout(() => { throw new Error('uncaught'); }));
  await leave(page);
  await site.settle();
  expect(site.collector.loaded).toEqual(['beam.js']);
  expect(site.sent.map(item => item.kind)).toEqual(['view']);
});

test('measures a page once and sends it when the page is hidden', async ({ page, site, browserName }) => {
  await site.open('/start', 'data-vitals="true"', heading);
  await site.settle();
  expect(site.collector.loaded).toEqual(['beam.js', 'beam.vitals.js']);
  await page.waitForTimeout(300);
  await leave(page);
  await leave(page);
  await site.settle();
  const measured = site.sent.filter(item => item.kind === 'vitals');
  expect(measured).toHaveLength(1);
  expect(measured[0].url).toContain('/start');
  expect(measured[0].vitals.ttfb).toBeGreaterThanOrEqual(0);
  expect(measured[0].vitals.age).toBeGreaterThan(0);
  expect(measured[0].id).not.toBe(site.sent[0].id);
  if (browserName === 'chromium') {
    expect(measured[0].vitals.fcp).toBeGreaterThan(0);
    expect(measured[0].vitals.lcp).toBeGreaterThan(0);
    expect(measured[0].vitals.cls).toBe(0);
  }
});

test('measures every view of a single-page app on its own', async ({ page, site, browserName }) => {
  test.skip(browserName !== 'chromium', 'Only Chromium reports layout shifts');
  await site.open('/first', 'data-vitals="true"', heading);
  await page.waitForTimeout(300);
  await page.evaluate(() => {
    history.pushState({}, '', '/second');
    document.title = 'Second';
  });
  await page.waitForTimeout(400);
  await page.evaluate(() => {
    const box = document.createElement('div');
    box.style.height = '300px';
    document.body.prepend(box);
  });
  await page.waitForTimeout(300);
  await leave(page);
  await site.settle();
  const [first, second] = site.sent.filter(item => item.kind === 'vitals');
  expect([first.url, first.title]).toEqual([`${site.pages.address}/first`, '/first']);
  expect(first.vitals.lcp).toBeGreaterThan(0);
  expect(first.vitals.cls).toBe(0);
  expect([second.url, second.title]).toEqual([`${site.pages.address}/second`, 'Second']);
  expect(second.vitals.lcp).toBeUndefined();
  expect(second.vitals.cls).toBeGreaterThan(0);
});

test('measures how long an interaction takes', async ({ page, site, browserName }) => {
  test.skip(browserName !== 'chromium', 'The other engines measure interactions only in newer versions');
  await site.open('/', 'data-vitals="true"', `${heading}<script>document.querySelector('button').onclick = () => { const end = performance.now() + 120; while (performance.now() < end); };</script>`);
  await site.settle();
  await page.click('button');
  await page.waitForTimeout(300);
  await leave(page);
  await site.settle();
  const [measured] = site.sent.filter(item => item.kind === 'vitals');
  expect(measured.vitals.inp).toBeGreaterThanOrEqual(120);
  expect(measured.vitals.inp).toBeLessThan(1000);
});

test('reports uncaught errors, rejections and caught exceptions', async ({ page, site }) => {
  page.on('pageerror', () => {});
  await site.open('/shop?email=ada@example.com#x', 'data-errors="true" data-release="1.4.0" data-environment="staging"');
  await site.settle();
  expect(site.collector.loaded).toEqual(['beam.js', 'beam.errors.js']);
  await page.evaluate(() => setTimeout(function load() { throw new TypeError('Nothing here'); }));
  await page.evaluate(() => void Promise.reject(new Error('Refused')));
  await page.evaluate(() => (window as any).beam.report(new RangeError('Too far'), { tags: { area: 'cart', apiToken: 'x' }, release: '1.5.0', fingerprint: ['cart'] }));
  await site.settle();
  const errors = site.sent.filter(item => item.kind === 'error');
  expect(errors.map(item => [item.error.name, item.error.message, item.error.handled]).sort()).toEqual([
    ['Error', 'Refused', false],
    ['RangeError', 'Too far', true],
    ['TypeError', 'Nothing here', false],
  ]);
  expect(new Set(errors.map(item => item.url))).toEqual(new Set([`${site.pages.address}/shop`]));
  const caught = errors.find(item => item.error.name === 'RangeError')!.error;
  expect([caught.release, caught.environment, caught.tags, caught.fingerprint]).toEqual(['1.5.0', 'staging', { area: 'cart' }, ['cart']]);
  expect(errors.find(item => item.error.name === 'TypeError')!.error).toMatchObject({ release: '1.4.0', environment: 'staging' });
});

test('keeps errors that happen before the second script is there', async ({ page, site }) => {
  await page.route('**/beam.errors.js', async route => {
    await new Promise(done => setTimeout(done, 400));
    await route.continue();
  });
  await site.open('/', 'data-errors="true"');
  await page.evaluate(() => (window as any).beam.report(new Error('early')));
  await page.waitForTimeout(700);
  expect(site.sent.filter(item => item.kind === 'error').map(item => item.error.message)).toEqual(['early']);
});

test('removes secrets before anything leaves the browser', async ({ page, site }) => {
  await site.open('/', 'data-errors="true"');
  await page.evaluate(() => (window as any).beam.report(new Error([
    'GET https://ada:pw1234@api.example/me?session=abc123&x=9 failed',
    'for ada.lovelace@example.com password="hunter two" Authorization: Bearer abcdef123456',
    'eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjM0In0.c2lnbmF0dXJl sk_live_0123456789abcdef',
    'card 4111 1111 1111 1111',
  ].join('\n'))));
  await site.settle();
  const body = JSON.stringify(site.sent.filter(item => item.kind === 'error').map(item => item.error.message));
  for (const secret of ['pw1234', 'abc123', 'ada.lovelace', 'hunter', 'abcdef123456', 'eyJ', 'sk_live', '4111']) {
    expect(body).not.toContain(secret);
  }
  expect(body).toContain('api.example/me?session=[hidden]&x=[hidden] failed');
});

test('sends few errors a minute and stops when the collector says so', async ({ page, site }) => {
  await site.open('/', 'data-errors="true"');
  await site.settle();
  await page.evaluate(() => {
    for (let index = 0; index < 50; index++) {
      (window as any).beam.report(new Error(`number ${index}`));
    }
  });
  await site.settle();
  expect(site.sent.filter(item => item.kind === 'error')).toHaveLength(20);

  site.collector.sent = [];
  await site.open('/', 'data-errors="true"');
  await site.settle();
  site.collector.statuses = [429];
  await page.evaluate(() => (window as any).beam.report(new Error('one')));
  await site.settle();
  await page.evaluate(() => (window as any).beam.report(new Error('two')));
  await site.settle();
  expect(site.sent.filter(item => item.kind === 'error')).toHaveLength(1);
});

test('reports the same error object once', async ({ page, site }) => {
  await site.open('/', 'data-errors="true"');
  await page.evaluate(() => {
    const error = new Error('same');
    (window as any).beam.report(error);
    (window as any).beam.report(error);
    (window as any).beam.report({ secret: 'object' });
    (window as any).beam.report('words');
  });
  await site.settle();
  expect(site.sent.filter(item => item.kind === 'error').map(item => item.error.message)).toEqual(['same', 'A value that is not an error', 'words']);
});
