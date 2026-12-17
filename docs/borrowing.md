# Borrowing Requests and Reservations

This first Day 4 batch is on the local `feature/borrowing` branch. It depends
on the Day 3 item listing commit on `feature/item-listings`.

## Try it locally

1. Run the API and frontend as described in the [README](../README.md#local-setup).
2. Use two verified local accounts. Account A creates an available **Borrow**
   listing. Account B opens that listing and chooses pickup and return dates.
3. Account B sends the request and opens **Borrowing requests** from the header.
4. Account A opens **Borrowing requests** and approves or declines the incoming
   request. A second overlapping request cannot be approved while the first
   remains approved.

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
| POST | `/api/borrowing/{id}/approve` | Owner approves a pending request |
| POST | `/api/borrowing/{id}/decline` | Owner declines a pending request |
| POST | `/api/borrowing/{id}/cancel` | Participant cancels a pending or approved request |

The creation body is `{ "listingId": "<uuid>", "startDate": "YYYY-MM-DD",
"endDate": "YYYY-MM-DD" }`. Both list endpoints support `page` and
`pageSize`, with a maximum page size of 100. Responses include only request,
item, date, status, and participant IDs. Contact information is not returned.

## Consistency and current scope

The `BorrowRequests` table has foreign keys, a valid-date check, a partial
unique index for duplicate active requests, and PostgreSQL's GiST exclusion
constraint for approved date ranges. The constraint uses half-open date ranges
so adjacent reservations are allowed. Approval also updates the listing row,
making a simultaneous listing archive or availability edit fail its row-version
check. Approved reservations block archiving or marking a listing unavailable
until cancelled.

This batch schedules reservations. Physical handover, active loans, returns,
donation requests, and exchanges are later Day 4 work. Cancellation is
available while a request is pending or approved because handover state is not
implemented yet.

Run the full backend suite with `dotnet test backend/ShareCircle.slnx` against
the guarded `sharecircle_test` database. The integration tests include
concurrent overlapping approvals. In `frontend`, run `npm test`,
`npm run lint`, and `npm run build`.
