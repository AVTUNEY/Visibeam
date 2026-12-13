import type { Page } from '@playwright/test';
import { collector, expect, isLive, owner, switchTheme, test, violations } from './support';

test.use({ storageState: owner.state });
test.describe.configure({ mode: 'serial' });

const agent = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:143.0) Gecko/20100101 Firefox/143.0';
let workspace = '';
let board = '';

const open = async (page: Page, path: string) => {
  await page.goto(path);
  await isLive(page);
};

const addSite = async (page: Page, name: string, views: string[]) => {
  await open(page, `${workspace}/new-site`);
  await page.getByLabel('Site name').fill(name);
  await page.getByLabel('Domain').fill(`${name.toLowerCase()}.example`);
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  const site = new URL(page.url()).pathname.split('/')[3];
  const events = [...views.map(url => ({ kind: 'view', url })), { kind: 'event', name: 'order', url: '/', properties: { size: 'large' } }];
  for (const event of events) {
    const send = () => page.request.post(`${collector}/api/collect`, { headers: { 'User-Agent': agent }, data: { site, host: `${name.toLowerCase()}.example`, ...event } });
    await expect.poll(async () => (await send()).status()).toBe(200);
  }
};

const cards = (page: Page) => page.getByRole('list', { name: 'Parts of the board' }).locator('> li');
const names = (page: Page) => cards(page).locator('h2').allTextContents();
const card = (page: Page, name: string) => cards(page).filter({ has: page.getByRole('heading', { name, exact: true }) });
const said = (page: Page) => page.getByRole('status').filter({ hasText: /position/i });

const addPart = async (page: Page, kind: string, place?: string) => {
  await page.getByRole('button', { name: 'Add part' }).click();
  const form = page.getByRole('dialog');
  await form.getByLabel('What it shows').selectOption({ label: kind });
  if (place) {
    await form.getByLabel('Site, link or pixel').selectOption({ label: place });
  }
  return form;
};

test.beforeAll(async ({ browser }) => {
  const page = await browser.newPage({ storageState: owner.state });
  await page.goto('/');
  workspace = new URL(page.url()).pathname;
  await addSite(page, 'Bakery', ['/', '/bread']);
  await addSite(page, 'Brewery', ['/beer']);
  await page.close();
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('a board is created and filled from two sites', async ({ page }) => {
  await open(page, workspace);
  await page.getByRole('navigation', { name: 'Workspace' }).getByRole('link', { name: 'Boards' }).click();
  await expect(page.getByRole('heading', { name: 'No boards yet' })).toBeVisible();
  expect(await violations(page)).toEqual([]);
  await page.getByRole('link', { name: 'New board' }).click();
  await page.getByLabel('Name', { exact: true }).fill('Monday');
  await page.getByLabel('Description').fill('For the team');
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Create board' }).click();
  await expect(page.getByRole('heading', { name: 'Edit Monday' })).toBeVisible();
  board = new URL(page.url()).pathname.replace('/edit', '');
  await isLive(page);

  await (await addPart(page, 'Key figures', 'Bakery')).getByRole('button', { name: 'Add to board' }).click();
  await expect(card(page, 'Key figures').locator('.readout').filter({ hasText: 'Page views' })).toContainText('2');
  const list = await addPart(page, 'List', 'Brewery');
  await list.getByLabel('List of').selectOption({ label: 'Pages' });
  expect(await violations(page)).toEqual([]);
  await list.getByRole('button', { name: 'Add to board' }).click();
  await expect(card(page, 'Pages')).toContainText('/beer');
  const property = await addPart(page, 'Event property', 'Bakery');
  await expect(property.getByLabel('Property name')).toHaveValue(/size/);
  await property.getByRole('button', { name: 'Add to board' }).click();
  await expect(card(page, 'size of order')).toContainText('large');
  const words = await addPart(page, 'Text');
  await words.getByLabel('Text', { exact: true }).fill('<b>Sale</b> last week');
  await words.getByLabel('Title').fill('Note');
  await words.getByRole('button', { name: 'Add to board' }).click();
  await expect(card(page, 'Note')).toContainText('<b>Sale</b> last week');
  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page).toHaveURL(new RegExp(`${board}$`));
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Monday');
  await expect.poll(() => names(page)).toEqual(['Key figures', 'Pages', 'size of order', 'Note']);
  await expect(card(page, 'Pages')).toContainText('/beer');
  await card(page, 'Pages').getByRole('link', { name: '/beer' }).click();
  await expect(page).toHaveURL(/f=/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Brewery');
});

test('parts move by keyboard, with words for what happened', async ({ page }) => {
  await open(page, `${board}/edit`);
  const grip = page.getByRole('button', { name: 'Move Key figures', exact: true });
  await grip.focus();
  await page.keyboard.press('Space');
  await expect(said(page)).toHaveText(/Key figures picked up. Position 1 of 4/);
  await page.keyboard.press('ArrowRight');
  await expect(said(page)).toHaveText('Key figures, position 2 of 4.');
  await expect(grip).toBeFocused();
  await page.keyboard.press('End');
  await expect(said(page)).toHaveText('Key figures, position 4 of 4.');
  await page.keyboard.press('Escape');
  await expect(said(page)).toHaveText('Key figures put back at position 1 of 4.');
  await expect(page.getByRole('button', { name: 'Undo' })).toBeDisabled();

  await page.keyboard.press('Space');
  await page.keyboard.press('ArrowDown');
  await expect(said(page)).toHaveText('Key figures, position 2 of 4.');
  await page.keyboard.press('Space');
  await expect(said(page)).toHaveText('Key figures put down at position 2 of 4.');
  expect(await names(page)).toEqual(['Pages', 'Key figures', 'size of order', 'Note']);
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect.poll(() => names(page)).toEqual(['Key figures', 'Pages', 'size of order', 'Note']);
});

test('parts move by dragging, change size and come back with undo', async ({ page }) => {
  await open(page, `${board}/edit`);
  await expect(card(page, 'Pages')).toContainText('/beer');
  await card(page, 'Note').scrollIntoViewIfNeeded();
  const from = (await page.getByRole('button', { name: 'Move Note', exact: true }).boundingBox())!;
  await page.mouse.move(from.x + 10, from.y + 10);
  await page.mouse.down();
  await page.mouse.move(from.x + 10, from.y - 60, { steps: 4 });
  const to = (await card(page, 'Pages').boundingBox())!;
  await page.mouse.move(to.x + 30, to.y + to.height / 2, { steps: 8 });
  await expect(page.locator('[data-drop]')).toHaveAttribute('data-drop', 'before');
  await page.mouse.up();
  await expect.poll(() => names(page)).toEqual(['Key figures', 'Note', 'Pages', 'size of order']);
  await expect(page.getByRole('button', { name: 'Move Note', exact: true })).toHaveAttribute('aria-pressed', 'false');

  const before = (await card(page, 'Note').boundingBox())!.width;
  await page.getByLabel('Width of Note').selectOption({ label: 'Full width' });
  await expect.poll(async () => (await card(page, 'Note').boundingBox())!.width).toBeGreaterThan(before * 1.5);
  await page.getByLabel('Height of Note').selectOption({ label: 'Tall' });
  await expect.poll(async () => (await card(page, 'Note').boundingBox())!.height).toBeGreaterThan(600);
  await page.getByRole('button', { name: 'Remove Note' }).click();
  await expect(card(page, 'Note')).toHaveCount(0);
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect(card(page, 'Note')).toBeVisible();

  await page.getByRole('navigation', { name: 'Workspace' }).getByRole('link', { name: 'Links' }).click();
  await expect(page.getByRole('alert')).toContainText('Your changes are not saved.');
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Keep editing' }).click();
  await expect(page.getByRole('alert')).toHaveCount(0);
  await page.getByRole('button', { name: 'Leave without saving' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Monday');
  expect(await names(page)).toEqual(['Key figures', 'Pages', 'size of order', 'Note']);
});

test('the period is in the address and reaches every part', async ({ page }) => {
  await open(page, `${board}?range=yesterday`);
  await expect(card(page, 'Key figures').locator('.readout').first()).toContainText('0');
  await expect(card(page, 'Pages')).toContainText('Nothing in this period.');
  await page.getByRole('button', { name: 'Period:' }).click();
  await page.getByRole('menuitemradio', { name: 'Today' }).click();
  await expect(page).toHaveURL(/range=today/);
  await expect(card(page, 'Pages')).toContainText('/beer');
  await page.getByRole('link', { name: 'Edit' }).click();
  await expect(page).toHaveURL(/edit\?range=today/);
});

test('a part is set up again and the board is renamed', async ({ page }) => {
  await open(page, `${board}/edit`);
  await page.getByRole('button', { name: 'Set up Pages' }).click();
  const form = page.getByRole('dialog');
  await form.getByLabel('Site, link or pixel').selectOption({ label: 'Bakery' });
  await form.getByRole('button', { name: 'Apply' }).click();
  await expect(card(page, 'Pages')).toContainText('/bread');
  await page.getByLabel('Name', { exact: true }).fill(' ');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Enter a name of up to 100 characters.')).toBeVisible();
  await page.getByLabel('Name', { exact: true }).fill('Tuesday');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tuesday');
});

test('a part says when its site is deleted and can be removed', async ({ page }) => {
  await open(page, `${board}/edit`);
  await (await addPart(page, 'World map', 'Brewery')).getByRole('button', { name: 'Add to board' }).click();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tuesday');
  await open(page, workspace);
  await page.getByRole('main').getByRole('link', { name: 'Brewery' }).click();
  await page.getByRole('link', { name: 'Settings' }).click();
  await page.getByRole('button', { name: 'Delete site' }).click();
  await page.getByLabel('Type Brewery to confirm').last().fill('Brewery');
  await page.getByRole('dialog').getByRole('button', { name: 'Delete site' }).click();
  await expect(page).toHaveURL(new RegExp(`${workspace}$`));

  await open(page, board);
  await expect(card(page, 'World map')).toContainText('no longer exists');
  await expect(card(page, 'Pages')).toContainText('/bread');
  await open(page, `${board}/edit`);
  await page.getByRole('button', { name: 'Remove World map' }).click();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tuesday');
  await expect(card(page, 'World map')).toHaveCount(0);
});

test('boards are readable in both themes and stand in order on phones', async ({ page }) => {
  await open(page, board);
  await expect(card(page, 'Pages')).toContainText('/bread');
  for (const theme of ['Dark', 'Light']) {
    await switchTheme(page, theme);
    await expect(card(page, 'Pages')).toContainText('/bread');
    expect(await violations(page)).toEqual([]);
  }
  await page.setViewportSize({ width: 390, height: 844 });
  const tops = await cards(page).evaluateAll(items => items.map(item => item.getBoundingClientRect()).map(box => [Math.round(box.left), Math.round(box.top)]));
  expect(new Set(tops.map(([left]) => left)).size).toBe(1);
  expect(tops.map(([, top]) => top)).toEqual(tops.map(([, top]) => top).sort((a, b) => a - b));
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
  await open(page, `${board}/edit`);
  await expect(card(page, 'Pages')).toContainText('/bread');
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
  expect(await violations(page)).toEqual([]);
});

test('a board is cloned and deleted', async ({ page }) => {
  await open(page, `${workspace}/boards`);
  await page.getByRole('button', { name: 'Clone Tuesday' }).click();
  await expect(page.getByRole('link', { name: 'Copy of Tuesday', exact: true })).toBeVisible();
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Delete Copy of Tuesday' }).click();
  await expect(page.getByRole('heading', { name: 'Delete Copy of Tuesday' })).toBeVisible();
  await page.getByRole('dialog').getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(page.getByRole('link', { name: 'Copy of Tuesday', exact: true })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Tuesday', exact: true })).toBeVisible();
});

test('the dashboard starts with a suggestion and stays personal', async ({ page }) => {
  await open(page, workspace);
  await page.getByRole('navigation', { name: 'Workspace' }).getByRole('link', { name: 'Dashboard' }).click();
  await expect(page.getByRole('heading', { name: 'Your dashboard is still empty' })).toBeVisible();
  await expect(card(page, 'Key figures')).toContainText('Visitors');
  await isLive(page);
  expect(await violations(page)).toEqual([]);
  await page.getByRole('button', { name: 'Keep this suggestion' }).click();
  await expect(page.getByRole('heading', { name: 'Your dashboard is still empty' })).toHaveCount(0);
  await page.getByRole('link', { name: 'Edit' }).click();
  await expect(page.getByRole('heading', { name: 'Edit dashboard' })).toBeVisible();
  await page.getByRole('button', { name: 'Remove Channels' }).click();
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Dashboard');
  await page.reload();
  await expect(card(page, 'Pages')).toBeVisible();
  await expect(card(page, 'Channels')).toHaveCount(0);
  await open(page, `${workspace}/boards`);
  await expect(page.getByRole('row')).toHaveCount(2);
});
