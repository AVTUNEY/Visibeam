import { expect, test } from './site';

test('sends one view on load', async ({ site }) => {
  await site.open('/start?x=1#top');
  await site.settle();
  expect(site.urls()).toEqual(['/start?x=1#top']);
  expect(site.sent[0].title).toBe('/start');
  expect(site.sent[0].id).toMatch(/^[0-9a-f-]{36}$/);
});

test('counts single-page navigation, back and forward', async ({ page, site }) => {
  await site.open('/');
  await page.evaluate(() => history.pushState({}, '', '/a'));
  await site.settle();
  await page.evaluate(() => history.pushState({}, '', '/b'));
  await site.settle();
  await page.evaluate(() => history.back());
  await site.settle();
  await page.evaluate(() => history.forward());
  await site.settle();
  expect(site.urls()).toEqual(['/', '/a', '/b', '/a', '/b']);
  expect(site.sent[2].referrer).toBe(`${site.pages.address}/a`);
});

test('keeps every view when navigations follow each other quickly', async ({ page, site }) => {
  await site.open('/');
  await page.evaluate(() => {
    history.pushState({}, '', '/a');
    history.pushState({}, '', '/b');
    history.replaceState({ scroll: 1 }, '');
    history.replaceState({}, '', '/b');
  });
  await site.settle();
  expect(site.urls()).toEqual(['/', '/a', '/b']);
});

test('does not count jumps inside the page', async ({ page, site }) => {
  await site.open('/', '', '<a href="#part">Part</a><p id="part">x</p>');
  await page.click('a');
  await site.settle();
  expect(site.urls()).toEqual(['/']);
});

test('sends a pending view when the page is left at once', async ({ page, site }) => {
  await site.open('/');
  await page.evaluate(() => {
    history.pushState({}, '', '/quick');
    location.href = '/next';
  });
  await page.waitForURL('**/next');
  await site.settle();
  expect(site.urls().sort()).toEqual(['/', '/next', '/quick']);
});

test('drops the query and the hash on request', async ({ site }) => {
  await site.open('/p?email=a@b.c#x', 'data-drop-query="true" data-drop-hash="true"');
  await site.settle();
  expect(site.urls()).toEqual(['/p']);
});

test('counts a page that the browser kept in memory', async ({ page, site }) => {
  await site.open('/');
  await page.evaluate(() => dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })));
  await site.settle();
  expect(site.urls()).toEqual(['/', '/']);
});
