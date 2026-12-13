// The staff side: the Café section in the backoffice moves the member's order
// along and replies to their message, and the member sees both.
const { test, expect } = require('@playwright/test');
const { backofficeURL, backofficeContext, runId, loadState, logInBackoffice, logInMember, staff, openPage, closePage, snap } = require('./helpers');

test.describe.configure({ mode: 'serial' });

let staffPage;
let memberPage;
const reply = `Acceptance ${runId}: yes, it lands on Thursday.`;

test.beforeAll(async ({ browser }) => {
  staffPage = await openPage(browser, '04-staff-in-the-backoffice', backofficeContext);
  // The member from the journey spec logs in again, with their current
  // password (the reset one, where that step ran).
  memberPage = await openPage(browser, '04-member-sees-the-staff-reply');
  const { email, password } = loadState();
  await logInMember(memberPage, { email, password });
});
test.afterEach(async () => {
  await snap(staffPage, `Backoffice: ${test.info().title}`);
  await snap(memberPage, `Member: ${test.info().title}`);
});
test.afterAll(async () => {
  await closePage(staffPage);
  await closePage(memberPage);
});

test('the inbox API refuses anyone not logged in to the backoffice', async ({ page }) => {
  // Asked from inside a browser page, so it goes through the same network
  // route (and any proxy) as the rest of the suite. The page is a static file
  // on the backoffice's own address: /umbraco itself redirects to its login
  // screen a moment after loading, which can cut the request off.
  await page.goto(`${backofficeURL}/App_Plugins/CafeInbox/umbraco-package.json`);
  const status = await page.evaluate(
    (url) => fetch(url, { credentials: 'omit' }).then((r) => r.status),
    `${backofficeURL}/umbraco/cafe-inbox/api/v1/orders`);
  expect(status).toBe(401);
});

test(`staff log in and see the Café section (${staff.user})`, async () => {
  await logInBackoffice(staffPage);
  await staffPage.goto(`${backofficeURL}/umbraco/section/cafe/dashboard/orders`);
  await expect(staffPage.locator('uui-box[headline="Orders"]')).toBeVisible();
});

test('staff mark the member\'s order ready, then collected', async () => {
  const { email } = loadState();
  const row = staffPage.locator('uui-table-row', { hasText: email });
  await expect(row).toHaveCount(1);
  await row.getByRole('button', { name: 'Mark order ready' }).click();
  await expect(staffPage.getByText(/is ready/).first()).toBeVisible();
  // Gone from Received; listed under Ready.
  await expect(staffPage.locator('uui-table-row', { hasText: email })).toHaveCount(0);

  await memberPage.goto('/dashboard/');
  await expect(memberPage.locator('.order-list__item').first().locator('.order-status')).toHaveText(/ready/i);

  await staffPage.getByRole('button', { name: 'Ready', exact: true }).click();
  const readyRow = staffPage.locator('uui-table-row', { hasText: email });
  await readyRow.getByRole('button', { name: 'Mark collected' }).click();
  await expect(staffPage.getByText(/is collected/).first()).toBeVisible();
  await memberPage.reload();
  await expect(memberPage.locator('.order-list__item').first().locator('.order-status')).toHaveText(/collected/i);
});

test('staff read the member\'s message and reply', async () => {
  const { messageText } = loadState();
  await staffPage.goto(`${backofficeURL}/umbraco/section/cafe/dashboard/messages`);
  const thread = staffPage.locator(`uui-ref-node[detail*="${runId}"]`);
  await expect(thread.first()).toBeVisible();
  await thread.first().click();
  await expect(staffPage.getByText(messageText)).toBeVisible();
  await staffPage.locator('uui-textarea textarea').fill(reply);
  await staffPage.getByRole('button', { name: 'Send reply' }).click();
  await expect(staffPage.getByText('Reply sent')).toBeVisible();
});

test('the member sees the reply, with an unread badge that clears', async () => {
  await memberPage.goto('/dashboard/');
  await expect(memberPage.locator('#member-nav .nav-badge')).toContainText('1');
  await memberPage.goto('/messages/');
  await expect(memberPage.locator('#message-list .message--cafe').last()).toContainText(reply);
  await expect(memberPage.locator('#member-nav .nav-badge')).toHaveCount(0);
});
