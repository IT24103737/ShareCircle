# Moderation

Administrators open Administration to view paginated member and listing controls. Each change requires a reason of 3 to 500 characters and records the acting administrator, target, action and UTC time in ModerationActions.

The eight platform statistic cards open paginated admin record lists. Registered accounts includes every account, while Verified active accounts includes accounts that are active with both email and phone verified. Listing, transaction and review lists use the same filters as their dashboard totals. These records require the current Admin role on every request.

Suspending a member disables account access and revokes existing refresh sessions atomically. Reactivation requires the member to log in again. Administrator accounts are protected from suspension through this interface.

Hiding a listing excludes its details, photo and wishlist entry from public access and prevents new requests and approvals. Existing transaction history and handover workflows remain accessible to eligible participants. Owners see a moderation notice in My listings. Owner edits and relisting preserve the moderation flag. Allowing a listing restores eligibility under its existing availability and archive status.

To try locally, sign in with an existing Admin account and open Administration. Enter a reason for a test listing, then select Hide listing. In another browser, check that listing is unavailable. Select Allow listing with a new reason to restore it. Suspend a test member, check that their session is rejected, then reactivate them and sign in again.

The authenticated admin endpoints are GET and PUT under /api/moderation/members and /api/moderation/listings. PUT requires the target ID in the path and a body containing restricted and reason. GET returns 20 records per page. Account emails and phone numbers are excluded from moderation lists. Reports and complaints intake remains future work.
