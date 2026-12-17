# Member dashboard

The private dashboard at `/dashboard` shows the signed-in member's active and archived listings, pending incoming requests by type, open outgoing requests, completed handovers, and unread messages. Each count comes from `GET /api/dashboard`, which uses the authenticated user ID rather than a client-supplied account ID. The response is not cached. Request counts are calculated across all pages.

To try it locally, sign in and open **Dashboard**. Create a listing and watch **Active listings** increase after returning to the dashboard. With a second account, request that item and reopen the owner's dashboard to see the corresponding incoming request count. Archive an eligible listing to see it move to **Archived listings**.
