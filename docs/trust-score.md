# Community trust score

Public member profiles show completed handovers, review count, and a score from 0 to 100. A member has no score until their first completed handover. Only completed borrowing, donation, and exchange records count; pending and cancelled requests do not.

The score starts at 50 after the first completed handover. Each completed handover adds four points, up to 20 points. Ratings adjust the score by up to 30 points: `(average rating - 3) × 15`, weighted by `min(review count / 3, 1)`. The final result is rounded and bounded to 0–100. This gives a new member's first review limited influence. Scores are calculated from current database records and are not stored separately.

The score is a community activity indicator, not an identity check, safety guarantee, or endorsement. The profile shows its underlying counts so visitors can interpret a score with little history. Email addresses, phone numbers, and private transaction details remain hidden.

To try it locally, open a public member profile with no completed handovers and check that it says **Building trust**. Complete a handover between two accounts, refresh that profile, then leave a review from the other account and refresh again. The handover count, review count, and score should update.
