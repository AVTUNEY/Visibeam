import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: 'tracker',
  fullyParallel: true,
  reporter: 'line',
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] } },
    { name: 'webkit', use: { ...devices['Desktop Safari'] } },
  ],
});
