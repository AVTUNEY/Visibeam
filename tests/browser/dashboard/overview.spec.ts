import { expect, isLive, owner, test, violations } from './support';

test.use({ storageState: owner.state });

test.beforeEach(async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: /Test shop/ }).click();
  await expect(page.locator('.readout').first()).toBeVisible();
  await isLive(page);
});

test.afterEach(({ problems }) => expect(problems).toEqual([]));

test('period, filter and back button live in the address', async ({ page }) => {
  await page.getByRole('button', { name: /^Period:/ }).click();
  await page.getByRole('menuitemradio', { name: 'Last 7 days' }).click();
  await expect(page).toHaveURL(/range=7d/);
  await expect(page.locator('.key')).toContainText('Visitors');
  await page.getByRole('link', { name: '/cups' }).first().click();
  await expect(page.locator('.filters')).toContainText('/cups');
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('1');
  await page.reload();
  await expect(page.locator('.filters')).toContainText('/cups');
  await page.goBack();
  await expect(page.locator('.filters li')).toHaveCount(0);
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('2');
});

test('menus work from the keyboard and give focus back', async ({ page }) => {
  const opener = page.getByRole('button', { name: /^Period:/ });
  await opener.focus();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('menuitemradio', { name: 'Last 30 days' })).toBeFocused();
  await page.keyboard.press('ArrowDown');
  await expect(page.getByRole('menuitemradio', { name: 'Last 90 days' })).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(opener).toBeFocused();
});

test('the command palette finds and opens', async ({ page }) => {
  await page.keyboard.press('ControlOrMeta+k');
  await page.keyboard.type('yesterday');
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/range=yesterday/);
  await expect(page.getByRole('dialog')).toHaveCount(0);
});

test('filters are added in the dialog and saved as a segment', async ({ page }) => {
  await page.getByRole('button', { name: 'Add filter' }).click();
  await page.getByLabel('What', { exact: true }).selectOption('EntryPage');
  await page.getByRole('button', { name: 'Apply' }).click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.getByLabel('Value', { exact: true }).fill('/nowhere');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('0');
  await page.getByRole('button', { name: 'Segments and cohorts' }).click();
  await page.getByRole('menuitem', { name: 'Save filters as a segment' }).click();
  await page.getByLabel('Segment name').fill('Nobody');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page).toHaveURL(/segment=/);
  await expect(page.locator('.filters li').first()).toContainText('Nobody');
  await expect(page.locator('.readout').filter({ hasText: 'Page views' })).toContainText('0');
});

for (const theme of ['Light', 'Dark']) {
  test(`meets WCAG 2.2 AA in the ${theme.toLowerCase()} theme`, async ({ page }) => {
    await page.getByRole('button', { name: 'Account' }).click();
    await page.getByRole('button', { name: theme, exact: true }).click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', theme.toLowerCase());
    await expect(page.locator('.plot svg')).toBeVisible();
    expect(await violations(page)).toEqual([]);
  });
}

test('fits every width', async ({ page }) => {
  for (const width of [390, 720, 1080, 1440, 2560]) {
    await page.setViewportSize({ width, height: 900 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
  }
});

test('speaks Georgian', async ({ page }) => {
  await page.getByRole('button', { name: 'Account' }).click();
  await page.getByRole('button', { name: 'ქართული' }).click();
  await expect(page.locator('html')).toHaveAttribute('lang', 'ka');
  await expect(page.getByRole('heading', { name: 'საიდან მოდიან ვიზიტორები?' })).toBeVisible();
});

test('refuses to open what is not yours and to redirect elsewhere', async ({ page, problems }) => {
  const response = await page.goto(page.url().replace(/[0-9a-f]{12}$/, '000000000000'));
  expect(response?.status()).toBe(404);
  await page.context().clearCookies();
  await page.goto('/sign-in?to=//evil.example');
  await page.getByLabel('Email').fill(owner.email);
  await page.getByLabel('Password').fill(owner.password);
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/^http:\/\/localhost:\d+\/w\//);
  problems.length = 0;
});

test('signing out ends the other open tabs', async ({ page }) => {
  await page.context().clearCookies();
  await page.goto('/sign-in');
  await page.getByLabel('Email').fill(owner.email);
  await page.getByLabel('Password').fill(owner.password);
  await page.keyboard.press('Enter');
  await page.getByRole('link', { name: /Test shop/ }).click();
  await expect(page.locator('.readout').first()).toBeVisible();

  const other = await page.context().newPage();
  await other.goto(page.url());
  await isLive(other);
  await other.getByRole('button', { name: 'Account' }).click();
  await other.getByRole('button', { name: 'Sign out' }).click();
  await expect(other).toHaveURL(/\/sign-in/);

  await expect(page).toHaveURL(/\/sign-in/, { timeout: 25_000 });
});
