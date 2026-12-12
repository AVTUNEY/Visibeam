import { chromium } from '@playwright/test';
import { mkdir } from 'node:fs/promises';

const [path = '/', name = 'page', ...only] = process.argv.slice(2);
const base = process.env.BASE_URL ?? 'http://localhost:5180';
const out = process.env.OUT ?? '../../.local/shots';
const email = process.env.SHOTS_EMAIL ?? 'nino@example.test';
const password = process.env.SHOTS_PASSWORD ?? 'local demo password';
const language = process.env.SHOTS_LANGUAGE ?? 'en';
const sizes = { phone: [390, 844], laptop: [1440, 900], wide: [2560, 1440] };

await mkdir(out, { recursive: true });
const browser = await chromium.launch();
const problems = [];
const signIn = await browser.newPage({ timezoneId: 'Asia/Tbilisi' });
await signIn.goto(`${base}/sign-in`);
await signIn.fill('#email', email);
await signIn.fill('#password', password);
await signIn.keyboard.press('Enter');
await signIn.waitForURL(/\/w\//);
const state = await signIn.context().storageState();

for (const [size, [width, height]] of Object.entries(sizes)) {
  for (const theme of ['light', 'dark']) {
    if (only.length && !only.includes(size) && !only.includes(theme) && !only.includes(`${size}-${theme}`)) {
      continue;
    }
    const context = await browser.newContext({ storageState: state, viewport: { width, height }, colorScheme: theme, timezoneId: 'Asia/Tbilisi', locale: language, hasTouch: size === 'phone' });
    const page = await context.newPage();
    page.on('console', message => ['error', 'warning'].includes(message.type()) && problems.push(`${size}-${theme}: ${message.text()}`));
    page.on('response', response => response.status() >= 400 && problems.push(`${response.status()} ${response.url()}`));
    page.on('pageerror', error => problems.push(`${size}-${theme}: ${error.message}`));
    await page.goto(base + path, { waitUntil: 'networkidle' });
    await page.waitForTimeout(700);
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
    if (overflow > 0) {
      problems.push(`${size}-${theme}: page is ${overflow}px too wide`);
    }
    await page.screenshot({ path: `${out}/${name}-${size}-${theme}.png`, fullPage: process.env.FULL !== '0' });
    await context.close();
  }
}

console.log(problems.length ? [...new Set(problems)].join('\n') : 'No console problems, no overflow.');
await browser.close();
