// @ts-check
// Clean Bean acceptance suite. See README.md for how to run it.
const { defineConfig } = require('@playwright/test');

// One id per run, shared by every spec file (workers inherit the env), so each
// run registers its own member and never collides with an earlier run.
process.env.RUN_ID ||= Date.now().toString(36);

const baseURL = (process.env.BASE_URL || 'http://localhost:39191').replace(/\/$/, '');

module.exports = defineConfig({
  testDir: './tests',
  // One worker, files in order: the member journey builds on itself, and the
  // site runs on SQLite, which doesn't like overlapping writes.
  workers: 1,
  fullyParallel: false,
  retries: 0,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL,
    ignoreHTTPSErrors: true,
    viewport: { width: 1440, height: 900 },
    trace: 'off',
    screenshot: 'only-on-failure',
    // CHROMIUM_PATH lets a machine whose preinstalled Chromium doesn't match
    // this Playwright version use it anyway.
    launchOptions: process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {},
  },
});
