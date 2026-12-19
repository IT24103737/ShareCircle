# Item history foundation

The public listing detail page shows the item's current listed condition and a
timeline of confirmed borrowing receipts and returns. The read-only endpoint is
`GET /api/listings/{id}/history`; it follows the same visibility rules as the
public listing endpoint. It does not return borrower identities or contact details.

Events come from existing borrowing transaction timestamps. A booking or an
owner's handover confirmation alone does not count as a completed handover.
The latest 50 confirmed borrowing transactions are included. The listing's
creation event is also shown.

This is the foundation for the Digital Condition Passport. It does **not** record
condition changes, damage reports, or signed handover assessments yet. The
condition label is the listing's current owner supplied value, not a verified
historical condition.
