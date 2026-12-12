import { expect, test as base, type Page } from '@playwright/test';
import { AxeBuilder } from '@axe-core/playwright';

export const collector = process.env.COLLECTOR_URL ?? 'http://localhost:5181';
export const owner = { email: 'owner@example.test', password: 'only for browser tests', state: 'test-results/owner.json' };

export const test = base.extend<{ problems: string[] }>({
  problems: [
    async ({ page }, use) => {
      const problems: string[] = [];
      page.on('pageerror', error => problems.push(error.message));
      page.on('console', message => message.type() === 'error' && problems.push(message.text()));
      await use(problems);
    },
    { auto: true },
  ],
});

export const isLive = async (page: Page) => {
  await page.locator('main[data-live], main:not(.page)').waitFor();
  await page.waitForFunction(() => document.title.length > 0);
};

export const switchTheme = async (page: Page, theme: string) => {
  await isLive(page);
  await page.getByRole('button', { name: 'Account' }).click();
  await page.getByRole('button', { name: theme, exact: true }).click();
  await expect(page.locator('html')).toHaveAttribute('data-theme', theme.toLowerCase());
};

export const violations = async (page: Page) => {
  await isLive(page);
  const result = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze();
  return result.violations.map(item => `${item.id}: ${item.nodes[0].html.slice(0, 120)}`);
};

export { expect } from '@playwright/test';
