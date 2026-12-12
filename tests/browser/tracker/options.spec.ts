import { expect, test } from './site';

test('sends events from code and from attributes', async ({ page, site }) => {
  await site.open('/', 'data-tag="beta"', '<button data-track="signup" data-track-plan="pro"><b>Go</b></button>');
  await page.evaluate(() => (window as any).beam.track('paid', { revenue: 12.5, currency: 'EUR' }));
  await page.click('b');
  await site.settle();
  const events = site.sent.filter(item => item.kind === 'event');
  expect(events.map(item => [item.name, item.properties, item.tag])).toEqual([
    ['paid', { revenue: 12.5, currency: 'EUR' }, 'beta'],
    ['signup', { plan: 'pro' }, 'beta'],
  ]);
});

test('carries the identity after identify', async ({ page, site }) => {
  await site.open('/');
  await page.evaluate(() => (window as any).beam.identify('ada', { plan: 'pro' }));
  await page.evaluate(() => (window as any).beam.track('x'));
  await site.settle();
  expect(site.sent.map(item => [item.kind, item.visitor])).toEqual([['view', undefined], ['identify', 'ada'], ['event', 'ada']]);
});

test('lets a hook edit or cancel what is sent', async ({ site }) => {
  await site.open('/secret', 'data-before-send="clean"', '', '<script>function clean(p) { return { ...p, url: "/hidden" }; }</script>');
  await site.settle();
  expect(site.urls()).toEqual(['/hidden']);
  site.collector.sent = [];
  await site.open('/secret', 'data-before-send="stop"', '', '<script>function stop() { return null; }</script>');
  await site.settle();
  expect(site.sent).toEqual([]);
});

test('waits for an asynchronous hook before following a link', async ({ page, site }) => {
  await site.open(
    '/',
    'data-before-send="slow"',
    '<a href="/next" data-track="leave">Next</a>',
    '<script>function slow(p) { return new Promise(done => setTimeout(() => done(p), 150)); }</script>',
  );
  await page.click('a');
  await page.waitForURL('**/next');
  await site.settle();
  expect(site.sent.filter(item => item.kind === 'event').map(item => item.name)).toEqual(['leave']);
});

for (const [name, attributes, head] of [
  ['another hostname', 'data-domains="other.example"', ''],
  ['automatic tracking off', 'data-auto="false"', ''],
  ['automatic views off', 'data-views="false"', ''],
  ['an opt-out', '', '<script>localStorage.setItem("beam.off", "1")</script>'],
  ['a do-not-track signal', 'data-do-not-track="true"', '<script>Object.defineProperty(navigator, "globalPrivacyControl", { value: true })</script>'],
]) {
  test(`sends no view with ${name}`, async ({ site }) => {
    await site.open('/', attributes, '', head);
    await site.settle();
    expect(site.sent).toEqual([]);
  });
}

test('replays calls made before it loaded', async ({ site }) => {
  await site.open('/', '', '', '<script>window.beam = { q: [["track", "early", { a: 1 }]] };</script>');
  await site.settle();
  expect(site.sent.map(item => [item.kind, item.name])).toEqual([['view', undefined], ['event', 'early']]);
});
