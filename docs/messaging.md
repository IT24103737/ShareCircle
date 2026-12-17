# Private listing conversations

Members can open a private conversation from another member's public listing.
The listing owner and the interested member are the only people who can read
or send messages in that conversation. A thread stays available to those two
members after the listing is archived; a new thread cannot be started from an
archived listing.

## Try it locally

1. Restart the API after the migration and refresh the frontend.
2. Keep account A signed in with a listing. With account B, open A's listing
   and choose **Message owner**.
3. Send a short message. Account A sees a red dot beside **Messages** and a
   bottom-right alert within about 15 seconds while ShareCircle is open.
4. As A, open **Messages**, read the private conversation, and reply. B receives
   a similar alert. Archive the listing if you want to check that the existing
   thread remains readable.

Do not put passwords, verification codes, or addresses in messages. Messages
are visible to the two conversation participants, not public visitors.

## API and safeguards

All endpoints require a valid access token:

| Method | Path | Purpose |
|---|---|---|
| POST | `/api/messages/threads` | Open or reuse a thread for a public listing |
| GET | `/api/messages/threads` | Page through the signed-in member's threads |
| GET | `/api/messages/threads/{id}` | Read messages in a participant's thread |
| POST | `/api/messages/threads/{id}` | Send a message in a participant's thread |

Thread creation accepts `{ "listingId": "<uuid>" }`; sending accepts
`{ "body": "text" }`. Bodies are trimmed and limited to 1000 characters.
The sender is taken from the validated JWT. Other accounts receive 404 when
they try to read or post to a private thread. The API limits each member to 30
messages in a rolling hour. The database has participant foreign keys and a
unique thread per listing and interested member. Sending a message and writing
its notification happen in the same database save. Notification text excludes
the message body.

This first messaging batch supports private text and paged history. Attachments,
blocking/reporting, and moderation tools remain later work.
