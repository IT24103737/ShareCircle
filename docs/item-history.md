# Item history foundation

The public listing detail page shows the item's current listed condition and a
timeline of confirmed borrowing receipts and returns. The read-only endpoint is
`GET /api/listings/{id}/history`; it follows the same visibility rules as the
public listing endpoint. It does not return borrower identities or contact details.

Events come from existing borrowing transaction timestamps. A booking or an
owner's handover confirmation alone does not count as a completed handover.
The latest 50 confirmed borrowing transactions are included. The listing's
creation event is also shown.

After a borrowing return is completed, the owner and borrower can each submit one
separate condition report with an optional note of up to 500 characters. Each
report is attributed by role in the public timeline and cannot be edited or
replaced. Reports can differ; neither is treated as an agreed assessment.
It does not automatically change the listing's current condition.

The passport does **not** include damage disputes, photos of changes, or signed
handover assessments yet. The
listing's condition label is the current owner supplied value, not a verified
historical condition. The report note is public, so do not enter personal details.
