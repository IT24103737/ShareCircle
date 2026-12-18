# Community request board

The Community needs page (`/community-requests`) lets visitors browse needs for items that are not yet listed. Visitors can search by title or description and filter by category or city. A signed-in, verified member can post a need and close or reopen their own request.

The API is `/api/community-requests`: `GET /` is public; `GET /mine`, `POST /`, `POST /{id}/close`, and `POST /{id}/reopen` require a member session. Results are paginated. The public response contains a display name and city, but no email, phone, or address. Closed requests and requests from inactive members are hidden from public browsing. Ownership is checked by the API for every state change.

The `AddCommunityItemRequests` migration adds a separate table linked to the existing users and item categories. Existing listings and transactions are unaffected.

## Try it locally

1. Restart the API so it applies the new migration at startup. Keep the PostgreSQL container running; do not reset its volume.
2. Open the frontend and select **Community needs** in the navigation.
3. Browse as a visitor, then log in and post a request using a category, item name, description, and city. Avoid contact details in the text.
4. Search for that item. Use **Close request** to remove it from public results, then **Reopen request** to show it again.

This first batch covers posting and discovery. Responses to a need and moderation controls are future work.
