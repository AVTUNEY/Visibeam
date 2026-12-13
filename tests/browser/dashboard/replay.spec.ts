import type { Browser, Page } from '@playwright/test';
import { AxeBuilder } from '@axe-core/playwright';
import { Pages } from '../tracker/server';
import { hostileMarkup, hostileMoments } from './hostile';
import { collector, expect, isLive, owner, switchTheme, test } from './support';

const agent = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';
const secret = 'Pa55-hunter-zwei';

const shopPage = `
  <style>body { margin: 0; font: 16px system-ui } header { padding: 24px; background: #20304a; color: #fff } main { max-width: 900px; margin: auto; padding: 24px }
  .cup { display: flex; gap: 16px; align-items: center; padding: 16px; margin: 16px 0; border: 1px solid #ccd; border-radius: 12px } button { padding: 12px 20px; border: 0; border-radius: 8px; background: #0a7; color: #fff }</style>
  <header>Pottery shop</header>
  <main><h1>Blue cups</h1>
    <div class="cup"><img width="120" height="80" src="/cup.png" alt=""><p>A cup for coffee</p><button class="buy" data-track="buy">Buy</button></div>
    <div class="cup"><img width="120" height="80" src="/cup.png" alt=""><p>A cup for tea</p><button class="details">Details</button></div>
    <form><label>Email <input id="email"></label> <label>Password <input id="password" type="password"></label></form>
    <p data-no-record>Balance 18.204</p>
    <div style="height: 1600px"></div><footer>Thank you</footer></main>`;

test.use({ storageState: owner.state });

let home = '';
let site = '';

const visit = async (browser: Browser, shop: Pages) => {
  const visitor = await browser.newPage({ userAgent: agent, viewport: { width: 1200, height: 800 } });
  await visitor.goto(`${shop.address}/cups`);
  await visitor.waitForTimeout(1200);
  await visitor.locator('#password').pressSequentially(secret);
  await visitor.locator('#email').pressSequentially('ada@mail.example');
  await visitor.locator('.buy').click();
  await visitor.locator('.buy').click();
  await visitor.locator('.details').click();
  await visitor.evaluate(() => void setTimeout(() => { throw new Error('Cart is broken'); }));
  await visitor.evaluate(() => scrollTo({ top: 900 }));
  await visitor.waitForTimeout(5500);
  await visitor.goto(`${shop.address}/thanks`);
  await visitor.waitForTimeout(6500);
  await visitor.close();
};

test.beforeAll(async ({ browser }) => {
  test.setTimeout(90_000);
  const context = await browser.newContext({ storageState: owner.state });
  const page = await context.newPage();
  await page.goto('/');
  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Recorded shop');
  await page.getByLabel('Domain').fill('recorded.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  home = new URL(page.url()).pathname;
  site = home.split('/')[3];
  await expect.poll(async () => (await page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agent }, data: { site, host: 'recorded.example', url: '/' } })).status()).toBe(200);

  await page.goto(`${home}/replays`);
  await expect(page.getByRole('heading', { name: 'Replays are switched off' })).toBeVisible();
  await page.goto(`${home}/heatmaps`);
  await page.getByRole('link', { name: 'Open the recorder settings' }).click();
  await isLive(page);
  const recorder = page.locator('section', { has: page.getByRole('heading', { name: 'Replays and heatmaps', exact: true }) });
  await expect(recorder.getByLabel('Record replays')).not.toBeChecked();
  await expect(recorder.getByLabel('What is hidden')).toHaveValue('strict');
  await recorder.getByLabel('Record replays').check();
  await recorder.getByLabel(/Count clicks/).check();
  await recorder.getByLabel('Visits to record, percent').fill('100');
  await recorder.getByLabel('Visits for heatmaps, percent').fill('100');
  await recorder.getByLabel('What is hidden').selectOption('moderate');
  await recorder.getByLabel('Elements to leave out').fill('.a[');
  await recorder.getByRole('button', { name: 'Save recorder settings' }).click();
  await expect(recorder.getByText('Use tags, classes, ids')).toBeVisible();
  await recorder.getByLabel('Elements to leave out').fill('.account');
  await recorder.getByRole('button', { name: 'Save recorder settings' }).click();
  await expect(recorder.getByText('It applies within 15 seconds')).toBeVisible();
  await context.close();

  const shop = new Pages();
  shop.render = () => `<!doctype html><html><head><title>Cups</title><script defer src="${collector}/beam.js" data-site="${site}" data-errors="true"></script></head><body>${shopPage}</body></html>`;
  await shop.start();
  const probe = await browser.newPage({ userAgent: agent });
  await expect
    .poll(async () => (await (await probe.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': 'Mozilla/5.0 (Windows NT 10.0) Chrome/140.0.0.0' }, data: { site, host: 'recorded.example', url: '/probe' } })).json()).recorder?.replay, { timeout: 25_000 })
    .toBe(true);
  await probe.close();
  await visit(browser, shop);
  shop.stop();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

const openFirst = async (page: Page) => {
  await page.goto(`${home}/replays`);
  await page.getByRole('table', { name: 'Replays' }).getByRole('row').nth(1).getByRole('link').click();
  await expect(page.locator('.replay')).toHaveAttribute('data-state', 'ready');
};

const ownViolations = async (page: Page) => {
  await isLive(page);
  const result = await new AxeBuilder({ page }).exclude('iframe').withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
  return result.violations.map(item => `${item.id}: ${item.nodes[0].html.slice(0, 160)}`);
};

const stageOf = (page: Page) => page.frames().find(frame => frame.url().endsWith('/replay-stage'))!;

const recorded = (page: Page) => page.frameLocator('.replay iframe, .heat iframe').frameLocator('iframe');

test('a visit is listed, found, and played with what happened in it', async ({ page }) => {
  await page.goto(`${home}/replays`);
  const table = page.getByRole('table', { name: 'Replays' });
  await expect(table.getByRole('row')).toHaveCount(2);
  await expect(table.getByRole('row').nth(1)).toContainText('/cups');
  await isLive(page);
  await page.getByLabel('Least length').selectOption('300');
  await expect(page).toHaveURL(/length=300/);
  await expect(page.locator('#content').getByText('Nothing matches.')).toBeVisible();
  await page.goto(`${home}/replays?find=cups&length=10`);
  await expect(table.getByRole('row')).toHaveCount(2);
  await page.goto(`${home}/replays?find=nowhere`);
  await expect(page.locator('#content').getByText('Nothing matches.')).toBeVisible();

  await openFirst(page);
  const list = page.getByRole('region', { name: 'What happened' });
  for (const text of ['Opened /cups', 'Event buy', 'Went wrong: Error: Cart is broken', 'Opened /thanks', 'Typed into a field']) {
    await expect(list.getByRole('button', { name: text }).first()).toBeVisible();
  }
  await expect(recorded(page).getByRole('heading', { name: 'Blue cups' })).toBeVisible();
  await expect(recorded(page).getByText('Balance')).toHaveCount(0);

  const line = page.getByRole('slider', { name: 'Position in the replay' });
  await line.focus();
  await page.keyboard.press('ArrowRight');
  await expect(line).toHaveAttribute('aria-valuetext', /^0:05 \/ 0:\d\d$/);
  await page.keyboard.press('Space');
  await expect(page.getByRole('button', { name: 'Pause', exact: true })).toBeVisible();
  await page.getByLabel('Speed').selectOption('8');
  await expect(page.getByRole('button', { name: 'Play', exact: true })).toBeVisible({ timeout: 10_000 });
  await list.getByRole('button', { name: 'Event buy' }).first().press('Enter');
  await expect(list.getByRole('button', { name: /Event buy|Clicked/ }).and(page.locator('[aria-current="true"]'))).toBeVisible();
  const text = await stageOf(page).evaluate(() => document.querySelector('iframe')!.contentDocument!.documentElement.outerHTML);
  expect(text).toContain('Blue cups');
  expect(text).not.toContain(secret);
  expect(text).not.toContain('ada@mail');
});

test('a replay is saved with a name, found again, and reached from the session and the error', async ({ page }) => {
  await openFirst(page);
  const keep = page.locator('section', { has: page.getByRole('heading', { name: 'Keep this replay' }) });
  await isLive(page);
  await keep.getByRole('button', { name: 'Save' }).click();
  await expect(keep.getByText('Give it a name')).toBeVisible();
  await keep.getByLabel('Name').fill('Broken cart');
  await keep.getByRole('button', { name: 'Save' }).click();
  await expect(page.getByRole('heading', { name: 'Broken cart' })).toBeVisible();
  await page.goto(`${home}/replays?view=saved`);
  await expect(page.getByRole('link', { name: 'Broken cart' })).toBeVisible();
  await page.getByRole('link', { name: 'Broken cart' }).click();
  await page.getByRole('link', { name: 'Open the session' }).click();
  await expect(page.getByRole('heading', { name: 'Replays of this session' })).toBeVisible();
  await page.getByRole('link', { name: 'Broken cart' }).click();
  await expect(page.locator('.replay')).toHaveAttribute('data-state', 'ready');

  await page.goto(`${home}/errors`);
  await page.getByRole('link', { name: 'Error: Cart is broken' }).click();
  await page.getByRole('link', { name: 'Watch what happened' }).click();
  await expect(page).toHaveURL(/replays\/.*/);
  await expect(page.locator('.replay')).toHaveAttribute('data-state', 'ready');
});

test('heatmaps show clicks and scroll depth on the page, by width, with tables', async ({ page }) => {
  await page.goto(`${home}/heatmaps?path=/cups`);
  const pages = page.getByRole('table', { name: 'Pages' });
  await expect(pages.getByRole('row').filter({ hasText: '/cups' })).toContainText(/3\s*1/);
  const elements = page.getByRole('table', { name: 'Most clicked elements' });
  await expect(elements.getByRole('row').nth(1)).toContainText('button.buy');
  await expect(elements.getByRole('row').nth(1)).toContainText('67%');
  await expect(page.locator('.heat')).toHaveAttribute('data-state', 'ready');
  await expect(recorded(page).getByRole('heading', { name: 'Blue cups' })).toBeVisible();
  const painted = await page.frameLocator('.heat iframe').locator('canvas').evaluate(element => {
    const canvas = element as HTMLCanvasElement;
    return canvas.getContext('2d')!.getImageData(0, 0, canvas.width, canvas.height).data.some(value => value > 0);
  });
  expect(painted).toBe(true);
  await page.getByRole('link', { name: 'Scroll depth' }).click();
  await expect(page.getByRole('table', { name: 'How much of the page was seen' }).getByRole('row').nth(1)).toContainText('100%');
  await expect(page.frameLocator('.heat iframe').locator('.band')).toHaveCount(10);
  await page.goto(`${home}/heatmaps?f=browser:is:Firefox`);
  await expect(page.locator('#content').getByText('Nothing matches.')).toBeVisible();
});

test('a hostile recording runs nothing, sends nothing and leads nowhere', async ({ page }) => {
  const evil = new Pages();
  const asked: string[] = [];
  evil.render = path => {
    asked.push(path);
    return 'caught';
  };
  await evil.start();
  page.on('request', request => request.url().startsWith(evil.address) && asked.push(request.url()));
  page.on('dialog', dialog => (asked.push(`dialog ${dialog.message()}`), dialog.dismiss()));
  const visitor = { 'User-Agent': 'Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/139.0.0.0 Safari/537.36' };
  const view = await page.request.post(`${collector}/api/collect`, { headers: visitor, data: { site, host: 'recorded.example', url: '/hostile' } });
  const { pass } = (await view.json()).recorder;
  await page.waitForTimeout(4500);
  const moments = hostileMoments(evil.address);
  const send = (path: string, head: object, content: unknown[]) =>
    page.request.post(`${collector}/api/collect/${path}`, { headers: visitor, data: Buffer.from(`${JSON.stringify({ pass, number: 0, now: Date.now(), packed: false, ...head })}\n${JSON.stringify(content)}`) });
  expect((await send('replay', {}, moments)).status()).toBe(200);
  expect((await send('page', { viewportWidth: 1200, pageWidth: 900, pageHeight: 1400 }, moments.slice(0, 2))).status()).toBe(200);
  const heat = { pass, now: Date.now(), items: [{ number: 1, at: Date.now(), viewportWidth: 1200, pageWidth: 900, pageHeight: 1400, x: 5, y: 5, element: '<img src=x onerror=alert(1)>' }] };
  expect((await page.request.post(`${collector}/api/collect/interactions`, { headers: visitor, data: Buffer.from(JSON.stringify(heat)) })).status()).toBe(200);

  await page.goto(`${home}/replays?find=hostile`);
  await page.getByRole('table', { name: 'Replays' }).getByRole('row').nth(1).getByRole('link').click();
  await expect(page.locator('.replay')).toHaveAttribute('data-state', 'ready');
  const address = page.url();
  await page.getByRole('button', { name: 'Play', exact: true }).click();
  await page.waitForTimeout(3000);
  await expect(recorded(page).getByText('Hostile heading')).toBeVisible();
  const stage = page.frames().find(frame => frame.url().endsWith('/replay-stage'))!;
  const inside = stage.childFrames()[0];
  expect(await stage.locator('iframe').getAttribute('sandbox')).toBe('allow-same-origin');
  expect(await inside.locator('[onload], [onerror], [onfocus], [onclick], script, [src^="http"], [href^="http"], [href^="javascript"], form[action]').count()).toBe(0);

  await page.goto(`${home}/heatmaps?path=/hostile`);
  await expect(page.locator('.heat')).toHaveAttribute('data-state', 'ready');
  await expect(page.getByRole('table', { name: 'Most clicked elements' })).toContainText('<img src=x onerror=alert(1)>');
  await page.goto(address);
  await expect(page.locator('.replay')).toHaveAttribute('data-state', 'ready');
  expect(asked).toEqual([]);
  expect(await page.evaluate(() => (window as any).hacked)).toBeUndefined();
  evil.stop();
});

test('the frame itself holds back what cleaning might miss', async ({ page, problems }) => {
  const evil = new Pages();
  const asked: string[] = [];
  evil.render = path => {
    asked.push(path);
    return 'caught';
  };
  await evil.start();
  await openFirst(page);
  const address = page.url();
  const stage = page.frames().find(frame => frame.url().endsWith('/replay-stage'))!;
  const policy = (await page.request.get('/replay-stage')).headers()['content-security-policy'];
  for (const rule of ["default-src 'none'", "connect-src 'none'", "form-action 'none'", "frame-ancestors 'self'", 'sandbox allow-scripts']) {
    expect(policy).toContain(rule);
  }
  await stage.locator('iframe').evaluate((frame, markup) => {
    const inside = (frame as HTMLIFrameElement).contentDocument!;
    inside.open();
    inside.write(`<html><body>${markup}</body></html>`);
    inside.close();
  }, hostileMarkup(evil.address));
  const inside = stage.childFrames()[0];
  await page.waitForTimeout(500);
  for (const action of ["document.querySelector('form').submit()", "document.querySelector('#away').click()", "document.querySelector('#script').click()"]) {
    await stage.evaluate(code => {
      const frame = document.querySelector('iframe')!;
      const [, selector, method] = /'(.+)'\)\.(\w+)/.exec(code)!;
      (frame.contentDocument!.querySelector(selector) as any)[method]();
    }, action);
  }
  await page.waitForTimeout(1000);
  expect(asked).toEqual([]);
  expect(page.url()).toBe(address);
  expect(await page.evaluate(() => (window as any).hacked)).toBeUndefined();
  expect(inside.isDetached()).toBe(false);
  evil.stop();
  expect(problems.length).toBeGreaterThan(0);
  expect(problems.filter(problem => !/Content Security Policy|sandbox|Blocked|Unsafe attempt|Failed to launch/i.test(problem))).toEqual([]);
  problems.length = 0;
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await page.goto(`${home}/replays`);
    await switchTheme(page, theme);
    expect(await ownViolations(page)).toEqual([]);
    await openFirst(page);
    expect(await ownViolations(page)).toEqual([]);
    await page.goto(`${home}/heatmaps`);
    await expect(page.locator('.heat')).toHaveAttribute('data-state', 'ready');
    expect(await ownViolations(page)).toEqual([]);
    await page.goto(`${home}/settings`);
    expect(await ownViolations(page)).toEqual([]);
  });
}

test('fits every width', async ({ page }) => {
  await openFirst(page);
  const replay = page.url();
  for (const address of [`${home}/replays`, replay, `${home}/heatmaps`, `${home}/heatmaps?show=scroll`, `${home}/settings`]) {
    await page.goto(address);
    for (const width of [390, 720, 1080, 1440, 2560]) {
      await page.setViewportSize({ width, height: 900 });
      await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
    }
  }
});

test('a replay is deleted after asking', async ({ page }) => {
  await page.goto(`${home}/replays?find=hostile`);
  await page.getByRole('table', { name: 'Replays' }).getByRole('row').nth(1).getByRole('link').click();
  await isLive(page);
  await page.getByRole('button', { name: 'Delete', exact: true }).click();
  await page.getByRole('button', { name: 'Delete for good' }).click();
  await expect(page).toHaveURL(/\/replays$/);
  await page.goto(`${home}/replays?find=hostile`);
  await expect(page.locator('#content').getByText('Nothing matches.')).toBeVisible();
});
