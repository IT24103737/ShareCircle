# Donation Requests

Donation requests are the next Day 4 batch on the local `feature/borrowing` branch.
They use the existing **Donate** listing type. A donation is assigned to one
recipient and completed only after both people confirm handover.

## Try it locally

1. Restart the API after this batch so it loads the new endpoints. Keep the
   frontend running and refresh the browser.
2. With account A, create an available **Donate** listing.
3. With account B, open the listing and choose **Request donation**. Open
   **Donations** in the header to see the sent request.
4. With account A, open **Donations** and choose **Approve donation**, then
   **Confirm handover**.
5. With account B, choose **Confirm receipt**. The request becomes Completed,
   and the listing is archived and removed from public browsing.

Use a second recipient account to test the single-recipient rule: while one
request is approved, another request for the same listing cannot be approved.
If either participant cancels the approved request before receipt, the listing
becomes available again. Do not confirm receipt until the item has been handed
over; the action completes and archives the listing.

## API and data rules

All `/api/donations` endpoints require authentication. `POST /api/donations`
accepts `{ "listingId": "<uuid>" }`. `GET /outgoing` and `GET /incoming`
support `page` and `pageSize`. The request actions are `POST /{id}/approve`,
`/{id}/decline`, `/{id}/cancel`, `/{id}/handover/confirm-owner`, and
`/{id}/handover/confirm-receipt`. Owners control approval and handover;
recipients confirm receipt. Either participant can cancel an uncompleted
request. Other accounts receive 404 for private actions.

The new `DonationRequests` table has foreign keys, a status check, row-version
concurrency control, and partial unique indexes for a single approved request
per listing and a single active request per recipient and listing. Approval
locks the listing row and makes it unavailable. Cancellation releases it.
Completion archives it. Listings with approved donations cannot be edited or
archived through the listing API. Public responses include member IDs but no
email addresses or phone numbers.

Exchange requests and verified physical handover evidence remain later work.
