import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: 'dashboard',
  workers: 1,
  reporter: 'line',
  use: {
    baseURL: process.env.BASE_URL ?? 'http://localhost:5180',
    timezoneId: 'Asia/Tbilisi',
    screenshot: 'only-on-failure',
    ...devices['Desktop Chrome'],
  },
  projects: [
    { name: 'first-run', testMatch: 'first-run.spec.ts' },
    { name: 'dashboard', testMatch: 'overview.spec.ts', dependencies: ['first-run'] },
    { name: 'compare', testMatch: 'compare.spec.ts', dependencies: ['first-run'] },
    { name: 'sites', testMatch: 'sites.spec.ts', dependencies: ['first-run'] },
    { name: 'events', testMatch: 'events.spec.ts', dependencies: ['first-run'] },
    { name: 'growth', testMatch: 'growth.spec.ts', dependencies: ['first-run'] },
    { name: 'monitoring', testMatch: 'monitoring.spec.ts', dependencies: ['first-run'] },
    { name: 'sessions', testMatch: 'sessions.spec.ts', dependencies: ['first-run'] },
    { name: 'behaviour', testMatch: 'behaviour.spec.ts', dependencies: ['first-run'] },
    { name: 'replay', testMatch: 'replay.spec.ts', dependencies: ['first-run'] },
    { name: 'links', testMatch: 'links.spec.ts', dependencies: ['first-run'] },
    { name: 'plans', testMatch: 'plans.spec.ts', dependencies: ['first-run'] },
    { name: 'people', testMatch: 'people.spec.ts', dependencies: ['first-run'] },
    { name: 'rest', testMatch: 'rest.spec.ts', dependencies: ['first-run'] },
    { name: 'signals', testMatch: 'signals.spec.ts', dependencies: ['first-run'] },
    { name: 'access', testMatch: 'access.spec.ts', dependencies: ['first-run'] },
    { name: 'boards', testMatch: 'boards.spec.ts', dependencies: ['first-run'] },
    { name: 'shares', testMatch: 'shares.spec.ts', dependencies: ['first-run'] },
    { name: 'clients', testMatch: 'clients.spec.ts', dependencies: ['first-run'] },
  ],
});
