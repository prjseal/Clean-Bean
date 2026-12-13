// A member's whole journey: register, save a usual, order it, message the
// café, log out, and reset the password by email. Runs in order; later steps
// build on earlier ones. The staff inbox spec that follows logs this member
// back in (with the new password, where the reset ran).
//
// Rate limit: login, register, forgot and reset share one per-minute
// allowance per IP (Cafe:RateLimits, 60 for now). This file makes 4
// posts and the next one 1, so even a limit of 5 fits one run.
const { test, expect } = require('@playwright/test');
const { member, runId, mailApi, saveState, waitForMail, openPage, closePage, snap } = require('./helpers');

test.describe.configure({ mode: 'serial' });

let page;
test.beforeAll(async ({ browser }) => { page = await openPage(browser, '03-member-journey'); });
test.afterEach(async () => { await snap(page, test.info().title); });
test.afterAll(async () => { await closePage(page); });

test('register a new member and land on the dashboard', async () => {
  await page.goto('/register/');
  await page.fill('#register-name', member.name);
  await page.fill('#register-email', member.email);
  await page.fill('#register-password', member.password);
  await page.fill('#register-confirm-password', member.password);
  await page.check('#register-form input[name=terms]');
  await page.click('#register-form button[type=submit]');
  await expect(page).toHaveURL(/\/dashboard\/?$/);
  await expect(page.locator('.member-title')).toHaveText('Welcome back, Acceptance.');
  saveState({ email: member.email, password: member.password });
});

test('a new member sees empty orders and messages', async () => {
  await expect(page.getByText('Nothing ordered yet')).toBeVisible();
  await expect(page.getByText('No messages yet')).toBeVisible();
  // The public header now offers "Your account" instead of "Log in".
  await page.goto('/');
  await expect(page.locator('#primary-nav').getByRole('link', { name: 'Your account' })).toBeVisible();
});

test('ordering needs a saved usual first', async () => {
  await page.goto('/place-order/');
  await expect(page.getByText('Save a usual first')).toBeVisible();
  await expect(page.locator('#order-form')).toHaveCount(0);
});

test('save a usual from the real drinks menu', async () => {
  await page.goto('/your-usual/');
  const drink = page.locator('#drink-options input[name=drink]').first();
  const drinkName = (await drink.locator('xpath=ancestor::label').innerText()).split('\n')[0].trim();
  await drink.check({ force: true });
  await page.selectOption('#usual-milk', 'Oat');
  await page.selectOption('#usual-size', 'Large');
  await page.check('#usual-extra-shot', { force: true });
  await page.fill('#usual-notes', `Acceptance ${runId}`);
  await page.click('#usual-form button[type=submit]');
  await expect(page.locator('.usual-form__status--success')).toBeVisible();
  await expect(page.locator('.usual-card__summary')).toContainText('Oat milk');
  saveState({ drinkName });
});

test('place an order and see it on the dashboard as Received', async () => {
  await page.goto('/place-order/');
  await page.selectOption('#order-pickup', '8:00am');
  await page.click('#order-form button[type=submit]');
  await expect(page.locator('#order-form .usual-form__status--success')).toContainText('Order placed for 8:00am');
  await page.goto('/dashboard/');
  const order = page.locator('.order-list__item').first();
  await expect(order).toContainText('Large');
  await expect(order.locator('.order-status')).toHaveText(/received/i);
});

test('send the café a message', async () => {
  const text = `Acceptance ${runId}: is the Kirinyaga back in?`;
  await page.goto('/messages/');
  await page.fill('#message-input', text);
  await page.click('#message-form button[type=submit]');
  await expect(page.locator('#message-list .message--member').last()).toContainText(text);
  await expect(page.locator('.message-compose__status')).toContainText('Sent');
  saveState({ messageText: text });
});

test('log out, and the member area is gated again', async () => {
  await page.locator('.member-nav__logout').click();
  await expect(page.locator('#primary-nav').getByRole('link', { name: 'Log in' })).toBeVisible();
  await page.goto('/dashboard/');
  await expect(page.locator('#login-form')).toBeVisible();
});

test('forgotten password: the page never says whether an account exists', async () => {
  const other = await page.context().browser().newContext();
  const p2 = await other.newPage();
  // A real account and an unknown address get exactly the same response.
  for (const email of [member.email, `nobody+${runId}@example.com`]) {
    await p2.goto('/forgot-password/');
    await p2.fill('#forgot-email', email);
    await p2.click('#forgot-password-form button[type=submit]');
    await expect(p2.locator('h1')).toHaveText('Check your email');
  }
  await other.close();
});

test('reset the password from the emailed link', async () => {
  test.skip(!mailApi, 'No caught-mail API on this site (set MAIL_API to follow the reset email)');
  const other = await page.context().browser().newContext();
  const p2 = await other.newPage();
  const mail = await waitForMail(/Reset your password/, { to: member.email });
  const link = mail.body.match(/https?:\/\/\S+reset-password\S+/)[0];
  const newPassword = `${member.password}x`;
  // The link is absolute; open the same path on the site under test.
  const url = new URL(link);
  await p2.goto(url.pathname + url.search);
  await p2.fill('#reset-password-new', newPassword);
  await p2.fill('#reset-password-confirm', newPassword);
  await p2.click('#reset-password-form button[type=submit]');
  await expect(p2.locator('h1')).toHaveText('Password reset');
  // The staff inbox spec logs in with this, which proves the reset worked.
  saveState({ password: newPassword });
  await other.close();
});
