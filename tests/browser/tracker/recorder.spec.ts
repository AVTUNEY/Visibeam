import type { Page } from '@playwright/test';
import { expect, test, type Site } from './site';

const recorder = { replay: true, heatmap: true, strict: true, longest: 600, leftOut: '.site-marked' };

const secrets = {
  password: 'Pa55-hunter-zwei',
  shown: 'Pa55-was-shown',
  card: '4242424242424242',
  code: '873-cvc',
  hidden: 'csrf-7f3a9b',
  typed: 'ada.lovelace@mail.example',
  essay: 'My private essay',
  editable: 'Written into a page',
  marked: 'Balance 18.204,77',
  chosen: 'Chosen-by-the-site',
  option: 'Secret-option',
  query: 'reset-token-5511',
  data: 'data-attribute-name',
  link: 'link-token-8812',
  image: 'avatar-of-ada',
  late: 'Late-marked-words',
  nested: 'Nested-in-marked',
  framed: 'Framed-paragraph',
  encapsulated: 'Inside-a-marked-host',
};
const words = { heading: 'Welcome back Ada', hint: 'Placeholder-words', tip: 'Tooltip-words', added: 'Added-later-words', shadow: 'Encapsulated-phrase', label: 'Button-label-words' };

const body = `
  <h1 title="${words.tip}" class="greeting">${words.heading}</h1>
  <form>
    <input id="password" type="password" value="${secrets.password}">
    <input id="shown" type="password">
    <input id="card" name="cardnumber" autocomplete="cc-number">
    <input id="code" autocomplete="cc-csc">
    <input type="hidden" name="anything" value="${secrets.hidden}">
    <input id="email" type="text" placeholder="${words.hint}">
    <textarea id="essay">${secrets.essay}</textarea>
    <select id="choice"><option>one</option><option value="${secrets.option}">${secrets.option}</option></select>
    <input id="agree" type="checkbox">
    <input type="button" value="${words.label}">
  </form>
  <div id="editable" contenteditable="true"></div>
  <div data-no-record id="marked"><p id="deep">${secrets.marked}<b id="deeper">${secrets.nested}</b></p></div>
  <div class="site-marked">${secrets.chosen}</div>
  <p data-customer="${secrets.data}">x</p>
  <a href="/open?token=${secrets.link}">open</a>
  <img src="/${secrets.image}.png" width="40" height="30" alt="">
  <p id="late">early</p>
  <div id="host"></div>
  <div data-no-record><div id="marked-host"></div></div>
  <div class="site-marked" id="chosen-host"></div>
  <iframe srcdoc='<p>${secrets.framed}</p><input type=password value=${secrets.password}>'></iframe>
  <div style="height:3000px"></div>`;

const everySecret = (site: Site) => {
  const bytes = site.collector.recorded.map(item => item.text + JSON.stringify(item.head)).join('\n');
  return { bytes, found: Object.entries(secrets).filter(([, secret]) => bytes.includes(secret)).map(([name]) => name) };
};

const waitForReplay = (site: Site) => expect.poll(() => site.collector.recorded.filter(item => item.path === 'replay').length).toBeGreaterThan(0);

const leave = (page: Page) =>
  page.evaluate(() => {
    Object.defineProperty(document, 'visibilityState', { value: 'hidden', configurable: true });
    document.dispatchEvent(new Event('visibilitychange'));
  });

const useEverything = async (page: Page) => {
  await page.locator('#password').pressSequentially(secrets.password);
  await page.locator('#shown').pressSequentially(secrets.shown.slice(0, 5));
  await page.evaluate(() => ((document.querySelector('#shown') as HTMLInputElement).type = 'text'));
  await page.locator('#shown').pressSequentially(secrets.shown.slice(5));
  await page.locator('#card').pressSequentially(secrets.card);
  await page.locator('#code').fill(secrets.code);
  await page.locator('#email').fill(secrets.typed);
  await page.locator('#essay').fill(`${secrets.essay} and more`);
  await page.locator('#editable').pressSequentially(secrets.editable);
  await page.locator('#choice').selectOption(secrets.option);
  await page.locator('#agree').check();
  await page.evaluate(
    ({ late, added, shadow, nested, marked, encapsulated }) => {
      const paragraph = document.querySelector('#late')!;
      paragraph.setAttribute('data-no-record', '');
      paragraph.firstChild!.textContent = late;
      paragraph.setAttribute('title', late);
      document.querySelector('#deeper')!.firstChild!.textContent = `${nested} again`;
      document.querySelector('#deep')!.append(Object.assign(document.createElement('i'), { textContent: marked }));
      document.body.append(Object.assign(document.createElement('p'), { textContent: added }));
      for (const name of ['#marked-host', '#chosen-host']) {
        const outer = document.querySelector(name)!.attachShadow({ mode: 'open' });
        outer.innerHTML = '<p>1</p><div></div>';
        const inner = outer.querySelector('div')!.attachShadow({ mode: 'open' });
        inner.innerHTML = '<p>2</p>';
        setTimeout(() => {
          for (const root of [outer, inner]) {
            root.append(encapsulated, Object.assign(document.createElement('b'), { textContent: encapsulated }));
            root.querySelector('p')!.firstChild!.textContent = encapsulated;
            root.querySelector('p')!.setAttribute('title', encapsulated);
          }
        }, 50);
      }
      document.querySelector('#host')!.attachShadow({ mode: 'open' }).innerHTML = `<p>${shadow}</p>`;
      document.querySelector('#password')!.setAttribute('value', 'Pa55-hunter-zwei');
      document.querySelector('#essay')!.textContent = 'My private essay';
      document.querySelector('#late')!.parentElement!.setAttribute('data-customer', 'data-attribute-name');
    },
    { ...secrets, ...words },
  );
  await page.locator('h1').click();
  await page.waitForTimeout(300);
  await leave(page);
};

test('is not loaded and sends nothing while the site has it off or the visit is not chosen', async ({ page, site }) => {
  await site.open('/', '', body);
  await page.locator('#email').fill(secrets.typed);
  await page.locator('h1').click();
  await site.settle();
  expect(site.collector.loaded).toEqual(['beam.js']);
  expect(site.collector.recorded).toEqual([]);
});

test('strict recordings hold no text, no input and nothing that was left out', async ({ page, site }) => {
  site.collector.recorder = recorder;
  site.collector.wantsPage = true;
  await site.open(`/account?reset=${secrets.query}#${secrets.query}`, 'data-drop-query="true" data-drop-hash="true"', body);
  await waitForReplay(site);
  await useEverything(page);
  await expect.poll(() => site.collector.recorded.filter(item => item.path === 'replay').length).toBeGreaterThan(1);
  await expect.poll(() => site.collector.recorded.some(item => item.path === 'page')).toBe(true);
  const { bytes, found } = everySecret(site);
  expect(found).toEqual([]);
  expect(Object.entries(words).filter(([, text]) => text.split(/[ -]/).some(word => bytes.includes(word))).map(([name]) => name)).toEqual([]);
  expect(bytes).toContain('******* **** ***');
  expect(bytes).toContain('••••••');
  expect(bytes).not.toMatch(/"isChecked":true|"checked"|"selected"/);
});

test('moderate recordings keep the words of the page and still no input', async ({ page, site }) => {
  site.collector.recorder = { ...recorder, strict: false };
  await site.open('/account', '', body);
  await waitForReplay(site);
  await useEverything(page);
  await expect.poll(() => site.collector.recorded.filter(item => item.path === 'replay').length).toBeGreaterThan(1);
  const { bytes, found } = everySecret(site);
  expect(found).toEqual([]);
  for (const text of [words.heading, words.hint, words.tip, words.added, words.shadow, words.label]) {
    expect(bytes).toContain(text);
  }
});

test('a strict recording holds no picture that is written into a style', async ({ page, site }) => {
  const pictured = (words: string) => `<p id="pictured" style='color:red;background:url("data:image/png;base64,${words}")'>x</p>`;
  site.collector.recorder = recorder;
  await site.open('/', '', pictured('Zmlyc3Q'));
  await waitForReplay(site);
  await page.evaluate(() => document.querySelector('#pictured')!.setAttribute('style', 'color:blue;background:url("data:image/png;base64,c2Vjb25k")'));
  await page.waitForTimeout(300);
  await leave(page);
  await expect.poll(() => everySecret(site).bytes).toContain('blue');
  const { bytes } = everySecret(site);
  expect(bytes).not.toContain('Zmlyc3Q');
  expect(bytes).not.toContain('c2Vjb25k');
});

test('the size of what was left out is not recorded', async ({ page, site }) => {
  site.collector.recorder = recorder;
  await site.open('/', '', '<span data-no-record style="font-size:20px">123456789012</span>');
  await waitForReplay(site);
  const { bytes } = everySecret(site);
  expect(bytes).toContain('data-left-out');
  expect(bytes).not.toContain('rr_width');
});

test('a broken selector of the site stops the recorder instead of recording too much', async ({ page, site }) => {
  site.collector.recorder = { ...recorder, leftOut: '.a[' };
  await site.open('/', '', body);
  await page.waitForTimeout(800);
  await page.locator('h1').click();
  await leave(page);
  await site.settle();
  expect(site.collector.loaded).toContain('beam.recorder.js');
  expect(site.collector.recorded).toEqual([]);
});

test('clicks and scrolls are sent without a replay, with the page they belong to', async ({ page, site }) => {
  site.collector.recorder = { ...recorder, replay: false };
  site.collector.wantsPage = true;
  await site.open('/long', '', body);
  await expect.poll(() => site.collector.loaded).toContain('beam.recorder.js');
  await page.waitForTimeout(300);
  await page.locator('h1').click({ position: { x: 10, y: 10 } });
  await page.locator('#marked').click();
  await page.evaluate(() => scrollTo(0, 1500));
  await page.waitForTimeout(500);
  await page.evaluate(() => history.pushState({}, '', '/next'));
  await expect.poll(() => site.collector.recorded.filter(item => item.path === 'interactions').length).toBeGreaterThan(0);
  const first = JSON.parse(site.collector.recorded.find(item => item.path === 'interactions')!.text);
  const clicks = first.items.filter((item: any) => item.number > 0);
  expect(clicks).toHaveLength(1);
  expect(clicks[0]).toMatchObject({ number: 1, element: 'h1.greeting' });
  expect(first.items.find((item: any) => item.number === 0).depth).toBeGreaterThan(50);
  expect(first.pass).toBe('pass-1');
  await page.waitForTimeout(800);
  await page.locator('h1').click({ position: { x: 10, y: 10 }, force: true });
  await leave(page);
  await expect.poll(() => site.collector.recorded.some(item => item.text.includes('pass-2') || item.head?.pass === 'pass-2')).toBe(true);
  expect(site.collector.recorded.filter(item => item.path === 'replay')).toEqual([]);
  await expect.poll(() => site.collector.recorded.some(item => item.path === 'page')).toBe(true);
});

test('the recorder stops when the collector refuses and when the time is over', async ({ page, site }) => {
  site.collector.recorder = { ...recorder, heatmap: false };
  site.collector.recordingStatus = 409;
  await site.open('/', '', body);
  await waitForReplay(site);
  await page.waitForTimeout(300);
  await page.locator('h1').click();
  await leave(page);
  await site.settle();
  expect(site.collector.recorded).toHaveLength(1);

  site.collector.recorded = [];
  site.collector.recordingStatus = 200;
  site.collector.recorder = { ...recorder, heatmap: false, longest: 1 };
  await page.goto('about:blank');
  await site.open('/', '', body);
  await waitForReplay(site);
  await page.waitForTimeout(1300);
  await page.locator('h1').click();
  await site.settle();
  const sent = site.collector.recorded.length;
  await page.locator('#email').fill('more');
  await leave(page);
  await site.settle();
  expect(site.collector.recorded).toHaveLength(sent);
});
