# Acceptance suite

41 Playwright tests that walk through the starter kit as a visitor, a member
and a member of staff: every public page, the contact form, registering,
saving a usual order, ordering, messaging, password reset, and the Café
section in the backoffice. Both install tests run it.

## Run it against the dev site

```bash
cd acceptance
npm install
npx playwright install chromium
node mail-sink.js &                 # catches the site's email
../tools/reset-site.sh              # optional: start from a fresh database
../tools/start-site.sh ../template/CleanBean.Site 39191 44391
npx playwright test
```

`start-site.sh` points the site's email at the mail sink and raises the form
rate limits so runs can go back to back. Stop the site with
`kill $(lsof -ti tcp:39191 -sTCP:LISTEN)`.

## What it needs

| Setting | Default | For |
|---|---|---|
| `BASE_URL` | `http://localhost:39191` | The site |
| `BACKOFFICE_URL` | `https://localhost:44391` | The backoffice (HTTPS) |
| `ADMIN_USER`, `ADMIN_PASSWORD` | `admin@example.com`, `1234567890` | Creating the staff user and deleting the test member |
| `STAFF_USER`, `STAFF_PASSWORD` | made by `00-setup.spec.js` | The Café section tests |
| `MAIL_API` | `http://localhost:37418/api/messages` | Reading the emails the site sent |
| `RECORD` | off (on when `CI` is set) | `1` films every browser and photographs the main steps |
| `EVIDENCE_DIR` | `acceptance/evidence` | Where the videos, screenshots and report of a recorded run go |
| `NEXTJS_URL` | not set | The Next.js site (`nextjs/`). The headless spec is skipped without it |

The mail sink listens for SMTP on port 2525 and serves what it caught on port
37418. The kit ships no users, so the first spec creates a staff user in the
"Café staff" group. The last spec deletes the member the run registered.

The files run in order with one worker: the member journey builds on itself,
and SQLite does not like overlapping writes.

## Videos and screenshots

Run with `RECORD=1` (GitHub Actions does this by itself) and the suite keeps a
record of what it did:

- `videos/` has one film per browser the suite opens: the member journey, the
  staff working in the backoffice Café section, the administrator adding the
  staff user. Tests that use Playwright's own page are filmed too, under
  `test-results/`.
- `screenshots/` has a full page picture after each step of the member journey
  and of the staff inbox, named in the order they were taken.
- `report/` is Playwright's HTML report with all of it attached. Open it with
  `npx playwright show-report evidence/report`.

The install tests put this in `.artifacts/acceptance-package/` and
`.artifacts/acceptance-template/`, and the pull request workflow uploads both
as the `acceptance-evidence` artifact. The logins on screen are the test
logins above, never real ones.
