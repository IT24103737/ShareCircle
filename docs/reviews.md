# Member reviews

Members may rate each other from 1 to 5 stars after a completed borrowing, donation, or exchange. Both participants may leave one review per transaction. The API checks completed transaction records and participant identities; a unique database index prevents duplicates. Reviews are shown on public member profiles with the reviewer's public display name. Email addresses and phone numbers are not returned.

To try it locally, complete a handover with two verified accounts. Open the other member's public profile, choose the completed transaction, select a rating, and post the review. The review then appears on the public profile. A pending or cancelled request cannot be reviewed.

Endpoints: `GET /api/reviews/members/{userId}`, authenticated `GET /api/reviews/opportunities`, and authenticated `POST /api/reviews`.
