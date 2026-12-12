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

Pending -> Approved -> Reserved -> Active -> ReturnPending -> Completed

Requests may also be rejected, cancelled or expired according
to their current state.

An approved request creates a borrowing transaction.
The transaction is completed only after return confirmation.

## Donation Workflow

Pending -> Approved -> Completed

Requests may also be rejected or cancelled before completion.

## Exchange Workflow

Pending -> Accepted -> AwaitingConfirmation -> Completed

Both participants must confirm the exchange.

## Authorization

Business rules must be enforced by the backend.
Frontend validation alone is not sufficient.

## Data Consistency

Critical transaction operations must use database transactions
and appropriate concurrency protection.

## Status

Business rules defined.
Implementation and automated verification pending.