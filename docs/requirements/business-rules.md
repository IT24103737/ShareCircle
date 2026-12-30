# ShareCircle - Business Rules

## General Rules

| ID | Rule |
|---|---|
| BR01 | Users cannot borrow their own items. |
| BR02 | Only authorized item owners can modify their listings. |
| BR03 | Approved borrowing reservations cannot overlap. |
| BR04 | Borrowing end dates must be after start dates. |
| BR05 | Unavailable items cannot be borrowed. |
| BR06 | Only authorized participants can update transactions. |
| BR07 | Reviews require completed transactions. |
| BR08 | Each participant can review the other participant once per transaction. |
| BR09 | Completed donation listings cannot be donated again. |
| BR10 | Exchange items must belong to their respective participants. |
| BR11 | Suspended users cannot initiate new transactions. |
| BR12 | QR verification tokens must expire and be single-use. |
| BR13 | Items involved in active transactions cannot be deleted. |
| BR14 | Exact residential addresses must not be publicly displayed. |
| BR15 | Transaction status transitions must be valid. |
| BR16 | A user cannot save the same listing to their wishlist twice. |
| BR17 | Review ratings must be between 1 and 5. |
| BR18 | Only one donation request may be approved per listing at a time. |
| BR19 | Both participants must confirm an exchange before completion. |
| BR20 | Conflicting reservations must be prevented during concurrent requests. |

## Borrowing Workflow

Borrowing requests support `Pending`, `Approved`, `Declined`, `Cancelled`, and
`Completed`. Approval creates a reserved borrowing transaction and protects
its half-open date range against overlapping approvals in PostgreSQL.

Pending -> Approved -> Reserved -> Active -> ReturnPending -> Completed

The owner and borrower confirm physical handover in order. The borrower then
starts the return, and the owner confirms it. Pending requests can be declined
or cancelled. Approved reservations can be cancelled before borrower receipt.
New requests and approvals are blocked while an item is physically on loan or
its return is pending. Handover and return can also use short-lived, single-use
QR codes. Both participants can submit separate condition reports after return.

## Donation Workflow

Pending -> Approved -> Completed

The owner confirms handover before the recipient confirms receipt. Requests
may also be declined or cancelled before completion.

## Exchange Workflow

Pending -> Approved -> Completed

Both participants must confirm the physical swap. A pending request can be
declined or cancelled; an approved request can be cancelled before either
participant confirms.

## Authorization

Business rules must be enforced by the backend.
Frontend validation alone is not sufficient.

## Data Consistency

Critical transaction operations must use database transactions
and appropriate concurrency protection.

## Status

Borrowing, donation, exchange, handover, return, and review rules are
implemented and covered by PostgreSQL integration tests. The code and EF Core
migrations are the source of truth for the exact constraints and transitions.
