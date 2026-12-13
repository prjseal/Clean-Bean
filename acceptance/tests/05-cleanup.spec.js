// Tidy up: delete this run's test member from the backoffice. Deleting a
// member also deletes their orders and messages (what the privacy policy
// promises when someone closes their account), so this checks that too.
// Needs a login with the Members section; skipped without one.
const { test, expect } = require('@playwright/test');
const { backofficeApi, admin, backofficeContext, loadState, logInBackoffice, openPage, closePage } = require('./helpers');

test('deleting the test member removes them and their orders and messages', async ({ browser }) => {
  test.skip(!admin.user, 'No ADMIN_USER/ADMIN_PASSWORD: the test member is left in place');
  const { email } = loadState();
  test.skip(!email, 'The member journey did not register anyone this run');

  const page = await openPage(browser, '05-admin-removes-the-test-member', backofficeContext);
  await logInBackoffice(page, admin);

  const api = backofficeApi(page);

  const found = await api(`/umbraco/management/api/v1/filter/member?filter=${encodeURIComponent(email)}&take=10`);
  expect(found.status).toBe(200);
  const memberRow = found.body.items.find((m) => m.email === email);
  expect(memberRow, `member ${email}`).toBeTruthy();

  const before = await api('/umbraco/cafe-inbox/api/v1/orders?take=200');
  expect(before.body.some((o) => o.memberEmail === email)).toBe(true);

  expect((await api(`/umbraco/management/api/v1/member/${memberRow.id}`, 'DELETE')).status).toBe(200);

  const after = await api('/umbraco/cafe-inbox/api/v1/orders?take=200');
  expect(after.body.some((o) => o.memberEmail === email)).toBe(false);
  const threads = await api('/umbraco/cafe-inbox/api/v1/threads');
  expect(threads.body.some((t) => t.memberKey === memberRow.id)).toBe(false);
  await closePage(page);
});
