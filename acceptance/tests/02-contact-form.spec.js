// The contact form validates on the server, stores the message and emails
// the café (the email check runs only where caught mail is readable).
const { test, expect } = require('@playwright/test');
const { mailApi, runId, waitForMail } = require('./helpers');

test('the server rejects a bad message, field by field', async ({ page }) => {
  await page.goto('/contact/');
  // Switch off the browser's own checks so the server's are what we see.
  await page.evaluate(() => {
    const form = document.getElementById('contact-form');
    form.querySelectorAll('[required],[minlength],[maxlength]').forEach((el) => {
      el.removeAttribute('required'); el.removeAttribute('minlength'); el.removeAttribute('maxlength');
    });
    form.querySelector('#contact-email').type = 'text';
  });
  await page.fill('#contact-email', 'not-an-email');
  await page.fill('#contact-message', 'short');
  await page.click('#contact-form button[type=submit]');
  await expect(page.locator('#contact-name-error')).toHaveText('Enter your name.');
  await expect(page.locator('#contact-email-error')).toHaveText('Enter a valid email address.');
  await expect(page.locator('#contact-message-error')).toContainText('between 10 and 2,000');
  await expect(page.locator('#contact-email')).toHaveValue('not-an-email');
});

const message = `Acceptance check ${runId}: do you have oat milk on Sundays?`;

test('a good message is accepted', async ({ page }) => {
  await page.goto('/contact/');
  await page.fill('#contact-name', 'Acceptance Tester');
  await page.fill('#contact-email', `acceptance+${runId}@example.com`);
  await page.fill('#contact-message', message);
  await page.click('#contact-form button[type=submit]');
  await expect(page.locator('#contact-form .auth-form__status')).toContainText('on its way');
});

test('the message is emailed to the café, with Reply-To set to the visitor', async () => {
  test.skip(!mailApi, 'No caught-mail API on this site (set MAIL_API to check the email)');
  const mail = await waitForMail(new RegExp(runId));
  expect(mail.subject).toBe('Contact form: message from Acceptance Tester');
  expect(mail.body).toContain(message);
  expect(mail.replyTo || '').toContain(`acceptance+${runId}@example.com`);
});
