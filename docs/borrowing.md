# Borrowing Requests and Reservations

This first Day 4 batch is on the local `feature/borrowing` branch. It depends
on the Day 3 item listing commit on `feature/item-listings`.

## Try it locally

1. Run the API and frontend as described in the [README](../README.md#local-setup).
2. Use two verified local accounts. Account A creates an available **Borrow**
   listing. Account B opens that listing and chooses pickup and return dates.
3. Account B sends the request and opens **Borrowing requests** from the header.
   Pending and approved requests appear under **Ongoing requests**. Completed
   returns appear under **Completed requests**. Declined and cancelled requests
   appear under **Closed requests**. Use the **Requests I sent** and
   **Requests I received** selector to switch between the two views. Under
   either view, choose **Ongoing**, **Completed**, or **Closed** to see that
   category's requests.
4. Account A opens **Borrowing requests** and approves or declines the incoming
   request. A second overlapping request cannot be approved while the first
   remains approved.
   If the listing has a cover photo, both request lists show a small thumbnail.
5. For an approved request, Account A chooses **Confirm handover**. Account B
   then chooses **Confirm receipt**. After using the item, Account B chooses
   **Start return**, and Account A chooses **Confirm return**. The request is
   completed and its reserved dates can be approved for another request.

The return date is the first day **after** the reservation. For example, a
pickup on January 10 and return on January 12 reserves January 10 and 11.
Owners cannot request their own items. Requests require an available Borrow
listing and a future date range.

## API

All endpoints below require a valid access token.

| Method | Path | Purpose |
|---|---|---|
| POST | `/api/borrowing` | Request a listed item and date range |
| GET | `/api/borrowing/outgoing` | Requests sent by the current member |
| GET | `/api/borrowing/incoming` | Requests for the current member's items |
| GET | `/api/borrowing/{id}/photo` | Listing photo for this request's owner or borrower |
| POST | `/api/borrowing/{id}/approve` | Owner approves a pending request |
| POST | `/api/borrowing/{id}/decline` | Owner declines a pending request |
| POST | `/api/borrowing/{id}/cancel` | Participant cancels a pending or approved request |
| POST | `/api/borrowing/{id}/handover/confirm-owner` | Owner confirms handover |
| POST | `/api/borrowing/{id}/handover/confirm-receipt` | Borrower confirms receipt |
| POST | `/api/borrowing/{id}/return/request` | Borrower starts return |
| POST | `/api/borrowing/{id}/return/confirm` | Owner confirms return |

The creation body is `{ "listingId": "<uuid>", "startDate": "YYYY-MM-DD",
"endDate": "YYYY-MM-DD" }`. Both list endpoints support `page`, `pageSize`,
and optional `group=Ongoing|Completed|Closed`. Omitting `group` returns all
statuses. The group filter runs before pagination, with a maximum page size of
100. Responses include only request,
item, date, status, and participant IDs. Contact information is not returned.
The request photo endpoint also works after the listing is archived, but only
for the two request participants. It returns 404 for unrelated members or a
request without a photo; it does not make archived photos public.

## Consistency and current scope

The `BorrowRequests` table has foreign keys, a valid-date check, a partial
unique index for duplicate active requests, and PostgreSQL's GiST exclusion
constraint for approved date ranges. The constraint uses half-open date ranges
so adjacent reservations are allowed. Approval also updates the listing row,
making a simultaneous listing archive or availability edit fail its row-version
check. Approved reservations block archiving or marking a listing unavailable
until cancelled.

Approval now creates a separate borrowing transaction in the same database
transaction. The additive migration creates reserved transactions for existing
approved requests, so previously approved local requests can continue through
handover. Each transition checks the signed-in participant and expected state.
Cancellation is available for pending requests or reserved transactions before
the borrower confirms receipt. Completing a return changes the request to
Completed, releasing the date reservation. Borrowing handover and return can
also be confirmed with [short-lived QR codes](qr-handover.md).

The listing's stored Available setting remains unchanged during a loan, but
the API rejects new borrowing requests and approvals while the item is physically
on loan or its return is pending, even for future non-overlapping dates. The API
reports `isOnLoan` from a borrowing transaction once the owner confirms handover,
including its Active and ReturnPending stages. **My listings** and the
public item detail show **On loan** while the item is out. The public
availability filter excludes it from **Available** results until return is
confirmed; it appears in **Unavailable** results during that period.

Run the full backend suite with `dotnet test backend/ShareCircle.slnx` against
the guarded `sharecircle_test` database. The integration tests include
concurrent overlapping approvals. In `frontend`, run `npm test`,
`npm run lint`, and `npm run build`.
