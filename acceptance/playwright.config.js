// @ts-check
// Clean Bean acceptance suite. See README.md for how to run it.
const { defineConfig } = require('@playwright/test');

// One id per run, shared by every spec file (workers inherit the env), so each
// run registers its own member and never collides with an earlier run.
process.env.RUN_ID ||= Date.now().toString(36);

// RECORD=1 (or CI) films every test and photographs it at the end. See
// tests/helpers.js for the specs that open their own pages.
const recording = process.env.RECORD === '1' || !!process.env.CI;
const evidenceDir = process.env.EVIDENCE_DIR || './evidence';

const baseURL = (process.env.BASE_URL || 'http://localhost:39191').replace(/\/$/, '');

module.exports = defineConfig({
  testDir: './tests',
  outputDir: recording ? `${evidenceDir}/test-results` : './test-results',
  // One worker, files in order: the member journey builds on itself, and the
  // site runs on SQLite, which doesn't like overlapping writes.
  workers: 1,
  fullyParallel: false,
  retries: 0,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { open: 'never', outputFolder: recording ? `${evidenceDir}/report` : './playwright-report' }]],
  use: {
    baseURL,
    ignoreHTTPSErrors: true,
    viewport: { width: 1440, height: 900 },
    trace: recording ? 'retain-on-failure' : 'off',
    screenshot: recording ? { mode: 'on', fullPage: true } : 'only-on-failure',
    video: recording ? 'on' : 'off',
    // CHROMIUM_PATH lets a machine whose preinstalled Chromium doesn't match
    // this Playwright version use it anyway.
    launchOptions: process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {},
  },
});
