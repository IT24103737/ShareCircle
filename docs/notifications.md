# In-app notifications

ShareCircle stores activity for the recipient in PostgreSQL. Borrowing,
donation, and exchange requests, decisions, cancellations, handover updates,
and new private messages create a notification in the same database save as the action. The notification uses
the sender's public display name when available, otherwise "A member". It
contains the item title and a link to the relevant request or conversation page; private email,
phone, address, and authentication data are excluded.

The signed-in browser checks `/api/notifications` every 15 seconds while the
tab is visible, and checks immediately when the tab becomes visible again.
This avoids a manual page refresh, with up to about 15 seconds of delay while
the tab remains open. A red dot marks an unread borrowing, donation, exchange,
or message update. New activity shows a bottom-right notice with a **View
request** or **View messages** action. Opening the relevant page marks that
category read and reloads its content. The notice can be dismissed; the unread
dot remains until the page is opened. Unread state survives login sessions.

The API is authenticated and scopes reads and updates to the current user:

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/notifications` | Unread counts and latest 50 unread messages |
| POST | `/api/notifications/seen` | Mark delivered message IDs as seen |
| POST | `/api/notifications/read/{category}` | Mark one category read |

The seen endpoint accepts up to 50 IDs and ignores IDs belonging to another
member. Marking a category read is idempotent. Request messages are rendered
as text in React, so member-chosen names and item titles cannot inject HTML.
This version uses short polling rather than persistent connections or
push notifications. Browser notifications and email digests remain future work.

## Try it locally

1. Restart the API after the migration and refresh the frontend. Keep two
   verified accounts signed in, one in each browser or private window.
2. Have account B send a borrowing, donation, or exchange request for account
   A's item while account A keeps ShareCircle open.
3. Within about 15 seconds, account A should see a bottom-right message and a
   red dot beside the matching request menu. Select **View request** to open
   the page; the dot clears. Approve the request, then watch account B's tab
   receive its own update.
