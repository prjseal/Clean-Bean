// Shared settings and small helpers for the acceptance suite.
const fs = require('fs');
const path = require('path');
const { expect, test } = require('@playwright/test');

const baseURL = (process.env.BASE_URL || 'http://localhost:39191').replace(/\/$/, '');
const isLocal = /localhost|127\.0\.0\.1/.test(baseURL);

// The backoffice. Locally the site serves it on the https port; on a real
// host it's the same origin as the site.
const backofficeURL = (process.env.BACKOFFICE_URL || (isLocal ? 'https://localhost:44391' : baseURL)).replace(/\/$/, '');

// A login that can delete members and add users, used by the setup and
// cleanup specs. Locally that's the administrator the dev site and the install
// tests create on first boot (appsettings.Development.json); on a real site
// pass ADMIN_USER/ADMIN_PASSWORD (or leave them unset to skip those steps).
const admin = {
  user: process.env.ADMIN_USER || (isLocal ? 'admin@example.com' : ''),
  password: process.env.ADMIN_PASSWORD || (isLocal ? '1234567890' : ''),
};

// A login with the Café section. The starter kit creates the "Café staff" user
// group but no user, so locally the setup spec adds this one to the group. On
// a real site pass STAFF_USER/STAFF_PASSWORD (any user in the "Café staff" or
// Administrators group).
const staff = {
  user: process.env.STAFF_USER || 'cafe-staff@example.com',
  password: process.env.STAFF_PASSWORD || 'CafeStaff-2026!',
  name: 'Café Staff',
  create: !process.env.STAFF_USER,
};

// Where to read caught email: the message list of mail-sink.js (or Papercut).
// Unset on a real site, so the email checks are skipped there.
const mailApi = process.env.MAIL_API || (isLocal ? 'http://localhost:37418/api/messages' : '');

// Every run creates its own member, so runs never collide. The address is on
// example.com (reserved, never delivered) and easy to find and delete later.
const runId = process.env.RUN_ID || `${Date.now().toString(36)}`;
const member = {
  name: 'Acceptance Tester',
  email: `acceptance+${runId}@example.com`,
  password: `Coffee${runId.slice(-4)}9`,
};

// State shared between spec files in one run (the journey builds on itself).
const stateFile = path.join(__dirname, '..', 'test-results', `state-${runId}.json`);
function saveState(data) {
  fs.mkdirSync(path.dirname(stateFile), { recursive: true });
  fs.writeFileSync(stateFile, JSON.stringify({ ...loadState(), ...data }, null, 2));
}
function loadState() {
  try { return JSON.parse(fs.readFileSync(stateFile, 'utf8')); } catch { return {}; }
}

async function mails() {
  const res = await fetch(mailApi);
  return res.ok ? res.json() : [];
}

/** Waits for an email whose subject or body matches (and, if given, sent to `to`), newest first. */
async function waitForMail(match, { to, timeout = 15_000 } = {}) {
  const until = Date.now() + timeout;
  while (Date.now() < until) {
    const found = (await mails()).find((m) => (match.test(m.subject) || match.test(m.body))
      && (!to || [].concat(m.to).join(' ').includes(to)));
    if (found) return found;
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error(`No email matching ${match} arrived within ${timeout}ms`);
}

async function logInMember(page, { email = member.email, password = member.password } = {}) {
  await page.goto('/log-in/');
  await page.fill('#login-email', email);
  await page.fill('#login-password', password);
  await page.click('#login-form button[type=submit]');
  await expect(page.locator('.member-title')).toContainText('Welcome back');
}

/**
 * Browser context options for the backoffice. A host with IIS Windows
 * Authentication switched on offers "Negotiate"/"NTLM" with every 401.
 * Without credentials to offer, headless Chromium waits forever for a login
 * dialog and the backoffice never loads; dummy credentials let it fail fast.
 */
const backofficeContext = {
  viewport: { width: 1536, height: 900 },
  ignoreHTTPSErrors: true,
  httpCredentials: { username: 'none', password: 'none' },
};

/** Logs in to the backoffice. Playwright's CSS locators reach into the login form's shadow DOM. */
async function logInBackoffice(page, login = staff) {
  await page.goto(`${backofficeURL}/umbraco`);
  await page.locator('input[name="username"]').fill(login.user);
  await page.locator('input[name="password"]').fill(login.password);
  await page.getByRole('button', { name: /^log ?in$/i }).click();
  await page.waitForURL((u) => !u.toString().includes('/login'), { timeout: 30_000 });
}

// Calls the Management API as the user logged in on this backoffice page.
// Umbraco 17's backoffice keeps its access token in a cookie the page cannot
// read, and the API only looks at that cookie when the request also carries
// the placeholder bearer token the backoffice itself sends.
function backofficeApi(page) {
  const once = (path, method, body) => page.evaluate(async ([p, m, b]) => {
    const headers = { Authorization: 'Bearer [redacted]' };
    if (b) headers['Content-Type'] = 'application/json';
    const res = await fetch(p, { method: m, credentials: 'include', headers, body: b ? JSON.stringify(b) : undefined });
    const text = await res.text();
    let json = null;
    try { json = text ? JSON.parse(text) : null; } catch { /* not JSON */ }
    return { status: res.status, body: json, text, created: res.headers.get('Umb-Generated-Resource') };
  }, [path, method, body]);

  // Just after logging in the backoffice is still swapping its login for a
  // token, and the API answers 401 until it has. Give it a few seconds.
  return async (path, method = 'GET', body) => {
    let result = await once(path, method, body);
    for (let attempt = 0; result.status === 401 && attempt < 20; attempt++) {
      await page.waitForTimeout(500);
      result = await once(path, method, body);
    }
    return result;
  };
}

// Evidence: with RECORD=1 (or on CI) every browser the suite opens is filmed
// and the main steps are photographed. Videos and screenshots land in
// EVIDENCE_DIR and are attached to the HTML report.
const recording = process.env.RECORD === '1' || !!process.env.CI;
const evidenceDir = path.resolve(process.env.EVIDENCE_DIR || path.join(__dirname, '..', 'evidence'));
const videoNames = new WeakMap();
let shot = 0;

// Opens a page in a context of its own (as the specs that share one page
// across tests need), filmed when recording is on.
async function openPage(browser, name, options = {}) {
  const context = await browser.newContext({
    ...options,
    ...(recording ? { recordVideo: { dir: path.join(evidenceDir, 'videos', '.tmp'), size: { width: 1440, height: 900 } } } : {}),
  });
  const page = await context.newPage();
  videoNames.set(page, name);
  return page;
}

// Closes a page from openPage and gives its video a readable name.
async function closePage(page) {
  const video = page.video();
  await page.context().close();
  if (!video) return;
  const file = path.join(evidenceDir, 'videos', `${videoNames.get(page) || 'page'}.webm`);
  await video.saveAs(file);
  await video.delete().catch(() => {});
  await test.info().attach(path.basename(file), { path: file, contentType: 'video/webm' }).catch(() => {});
}

// A full-page screenshot of a step worth seeing, numbered in the order taken.
async function snap(page, name) {
  if (!recording) return;
  shot += 1;
  const slug = name.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  const file = path.join(evidenceDir, 'screenshots', `${path.basename(test.info().file, '.spec.js')}-${String(shot).padStart(2, '0')}-${slug}.png`);
  await page.screenshot({ path: file, fullPage: true }).catch(() => {});
  if (fs.existsSync(file)) await test.info().attach(name, { path: file, contentType: 'image/png' });
}

module.exports = {
  backofficeApi, openPage, closePage, snap, recording, evidenceDir,
  baseURL, backofficeURL, isLocal, staff, admin, mailApi, runId, member,
  backofficeContext, saveState, loadState, waitForMail, logInMember, logInBackoffice,
};
