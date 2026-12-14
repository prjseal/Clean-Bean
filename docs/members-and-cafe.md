# Members and the Café section

Customers register on the site, save their usual order, order it for pickup
and message the café. Staff see the orders and messages in a section of the
backoffice called **Café**. This page explains both sides and where the data
lives.

The member side is the `CleanBean.Membership` package. The staff side is
`CleanBean.Backoffice`. Both depend on `CleanBean.Core`, which holds the
database tables.

## The member side

![A member's dashboard](images/dashboard.png)

| Page | Address | What it does |
|---|---|---|
| Register | `/register/` | Name, email, password (twice) and agreement to the terms. The member is created in the **Customers** group, logged in and sent to the dashboard |
| Log in | `/login/` | Email and password. Five wrong passwords lock the member out for ten minutes |
| Forgot Password | `/forgot-password/` | Emails a reset link. It always says "check your email", so it never reveals whether an account exists |
| Reset Password | `/reset-password/` | Sets a new password from the emailed link |
| Dashboard | `/dashboard/` | The member's usual, their latest messages and their recent orders with each one's status |
| Your Usual | `/your-usual/` | Pick a drink from the menu, milk (Whole, Oat, Almond, None), size (Regular, Large), an extra shot, the morning bake and a note |
| Place Order | `/place-order/` | Orders the saved usual for a pickup time (as soon as possible, 7:30am, 8:00am or 12:30pm). It asks for a usual first if there is none |
| Messages | `/messages/` | A single conversation with the café. Replies from staff show with an unread badge until the member opens them |
| Member Perks | `/member-perks/` | A content page for members only |

The member pages are protected for the Customers group. A visitor who is not
logged in is shown the log in form. When logged in, the main navigation shows
"Your account" in place of "Log in".

Passwords need at least eight characters with a letter and a number. These
rules, and the ten minute lockout, are defaults the kit sets in code: see
[Configuration](configuration.md#defaults-set-in-code) to change them.

Every member form is protected against cross-site request forgery and rate
limited per visitor ([Configuration](configuration.md#rate-limits)).

### Deleting a member

Deleting a member in the backoffice also deletes their orders and messages.
Contact form messages are not tied to members and stay.

## The staff side: the Café section

The Café section has two dashboards. The screenshots below were taken on
Umbraco 19. On 17 the dashboards are the same, and the top bar has no Library.

### Orders

![The Orders dashboard](images/cafe-orders.png)

Every order, newest first, with the member, the drink and its options, and the
pickup time. Filter by status with the buttons at the top. Each order moves one
step at a time:

```
Received  →  Ready  →  Collected
```

**Mark order ready** and **Mark collected** move it on. An order cannot skip a
step or go backwards. The member sees the new status on their dashboard.

### Messages

![The Messages dashboard](images/cafe-messages.png)

One conversation per member who has written in, most recent first, with a
count of unread messages. Opening a conversation marks the member's messages
as read. Type a reply and press **Send reply**: it is signed with your name,
and the member sees it on their Messages page.

### Who can see it

| User group | Sees |
|---|---|
| **Café staff** (`cafeStaff`) | The Café section only. Created by the kit on start, with no users in it |
| **Administrators** | Everything, including the Café section, which the kit adds to the group on start |
| Any other group | Nothing of the Café section until you tick it in the group's sections |

To give someone access, create a user and put them in Café staff, or add the
Café section to one of your own groups. Contact form messages are not shown
in the Café section: they are emailed (see
[Configuration](configuration.md#email)) and stored in the database.

### The inbox API

The two dashboards call a small API under
`/umbraco/cafe-inbox/api/v1/`. It needs a backoffice login, and every call
also checks that the user can see the Café section: anyone else gets a 403.
It has its own Swagger document, **Café Inbox API** (`cafe-inbox`), listed at
`/umbraco/swagger` next to Umbraco's own.

| Call | Does |
|---|---|
| `GET orders?status=&take=50` | Orders, newest first. `status` is Received, Ready or Collected. `take` is 1 to 200 |
| `POST orders/{id}/status` with `{"status":"Ready"}` | Moves an order to the next status. 409 if that is not the next step |
| `GET threads` | One row per conversation: member key, name, email, last message, unread count |
| `GET threads/{memberKey}` | The whole conversation, oldest first. Marks it read by staff |
| `POST threads/{memberKey}/reply` with `{"body":"..."}` | Adds a staff reply (up to 2,000 characters) |

## Two-factor login for backoffice users

`CleanBean.Backoffice` also adds **authenticator app two-factor login** for
backoffice users. Any app that reads a time based one-time password QR code
works, for example Google Authenticator, Microsoft Authenticator or 1Password.

1. In the backoffice, open your user profile (top right).
2. Choose **Configure Two-Factor**, then the authenticator app provider.
3. Scan the QR code. The account appears in the app as "Clean Bean
   backoffice".
4. Type the six-digit code to confirm.

From then on the backoffice asks for a code after the password. It is
optional for each user. It is not offered to members.

## Where the data lives

Orders, messages and contact form messages are not Umbraco content. They live
in three tables that the kit creates on start when they are missing, in the
same database as Umbraco:

| Table | Holds |
|---|---|
| `cleanBeanContactSubmission` | Contact form messages: name, email, message, when |
| `cleanBeanOrder` | Orders: member, drink, milk, size, extra shot, bake, notes, pickup, status, when created and updated |
| `cleanBeanMessage` | Messages: member, from staff or not, the staff user, body, when, and when each side read it |

Members' usual orders are stored on the member itself, in six properties (see
[Content model](content-model.md#members)).

On Umbraco 17 the tables are made by statements that each run on their own,
outside any transaction, not by a migration plan as on 19: on a new SQLite
site a migration plan could stop the first start for good (see
[`umbraco-bugs/`](../umbraco-bugs/sqlite-first-boot-deadlock-on-17.md)).

Back these tables up with the rest of the database. uSync does not export
them, so they do not move between environments with uSync.
