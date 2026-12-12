import { collector, expect, owner, test, violations } from './support';
import { Pages } from '../tracker/server';

test('creates the owner, a site, and shows the first real visit', async ({ page, browser, problems }) => {
  await page.goto('/');
  await expect(page).toHaveURL(/\/setup$/);
  expect(await violations(page)).toEqual([]);

  await page.getByLabel('One-time code').fill('WRONGCODE234');
  await page.getByLabel('Your name').fill('Test Owner');
  await page.getByLabel('Email').fill(owner.email);
  await page.getByLabel('Password').fill(owner.password);
  await page.getByLabel('Workspace name').fill('Browser tests');
  await page.getByRole('button', { name: 'Create owner account' }).click();
  await expect(page.getByText('This is not the code')).toBeVisible();

  await page.getByLabel('One-time code').fill(process.env.SETUP_CODE ?? '');
  await page.getByLabel('Password').fill(owner.password);
  await page.getByRole('button', { name: 'Create owner account' }).click();
  await expect(page.getByRole('heading', { name: 'No sites yet' })).toBeVisible();

  await page.getByRole('link', { name: 'Add a site' }).first().click();
  await page.getByLabel('Site name').fill('Test shop');
  await page.getByLabel('Domain').fill('shop.example');
  await page.getByRole('button', { name: 'Create site' }).click();
  await expect(page.getByRole('heading', { name: 'Waiting for the first visit' })).toBeVisible();
  expect(await violations(page)).toEqual([]);

  const site = new URL(page.url()).pathname.split('/').pop();
  const visitor = await browser.newPage({ userAgent: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15' });
  const shop = new Pages();
  shop.render = () =>
    `<!doctype html><title>Shop</title><script defer src="${collector}/beam.js" data-site="${site}"></script><button data-track="buy">Buy</button>`;
  await shop.start();
  await visitor.goto(shop.address);
  await visitor.evaluate(() => history.pushState({}, '', '/cups'));
  await visitor.waitForTimeout(400);
  await visitor.getByRole('button').click();
  await visitor.waitForTimeout(300);
  await visitor.close();
  shop.stop();

  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('2', { timeout: 10_000 });
  await expect(page.locator('.readout').filter({ hasText: 'Visitors' })).toContainText('1');
  await expect(page.locator('.readout').filter({ hasText: 'Bounce rate' })).toContainText('0%');
  await expect(page.getByRole('row', { name: /\/cups/ }).first()).toBeVisible();
  await expect(page.getByRole('row', { name: /Safari/ })).toBeVisible();
  await page.context().storageState({ path: owner.state });
  expect(problems).toEqual([]);
});
