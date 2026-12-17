# Exchange Requests

Exchange requests are the next Day 4 batch on the local `feature/borrowing`
branch. A member offers one of their available **Exchange** listings for an
available Exchange listing owned by another verified member.

## Try it locally

1. Restart the API after this batch and refresh the frontend.
2. With account A, create an available **Exchange** listing. With account B,
   create a different available Exchange listing.
3. As account B, open account A's listing, choose your own listing in
   **Your item to offer**, and select **Send exchange request**.
4. As account A, open **Exchanges** in the header and choose **Approve exchange**.
   Both listings become unavailable to other exchanges.
5. After swapping the items in person, each member selects **Confirm swap**
   from their own Exchanges page. When both confirm, the request becomes
   Completed and both listings are archived.

Either participant can cancel before the first swap confirmation. Cancellation
releases both listings. Once one person confirms, the request waits for the
other person's confirmation; cancellation is blocked to avoid claiming that an
already reported handover never happened. Only confirm after the physical swap.

## API and data rules

All `/api/exchanges` endpoints require authentication. `POST /api/exchanges`
accepts `{ "requestedListingId": "<uuid>", "offeredListingId": "<uuid>" }`.
`GET /outgoing` and `GET /incoming` support `page` and `pageSize`. The actions
are `POST /{id}/approve`, `/{id}/decline`, `/{id}/cancel`, and `/{id}/confirm`.
Only the requested listing's owner can approve or decline. Only participants
can confirm or cancel. Other accounts receive 404 for private actions.

Approval locks both listing rows in a consistent order, checks their owners,
type, category and availability, then reserves both in one transaction.
The `ExchangeRequests` table has foreign keys, a check that the two listings
differ, row-version concurrency control, and an active duplicate-request
index. Approved exchanges block editing and archiving either listing.
Completion archives both. Public responses contain no private contact details.

Physical proof, disputes, and QR handover verification remain later work.
