# Community request board

The Community needs page (`/community-requests`) lets visitors browse needs for items that are not yet listed. Visitors can search by title or description and filter by category or city. A signed-in, verified member can post a need and close or reopen their own request.

The page presents **Open requests**, **Your open offers**, and **Your requests** as separate sections with headings and dividers. The **Ask your community** form is its own section below personal requests, so posting a new need is visually distinct from managing existing ones.

The API is `/api/community-requests`: `GET /` is public; `GET /mine`, `POST /`, `POST /{id}/close`, and `POST /{id}/reopen` require a member session. Results are paginated. The public response contains a display name and city, but no email, phone, or address. Closed requests and requests from inactive members are hidden from public browsing. Ownership is checked by the API for every state change.

Verified members can respond to an open need with one of their available public listings and a short message. `POST /api/community-requests/{id}/offers` validates that the member owns the listing, then opens a private conversation with the requester and sends the offer there. The existing message notification alerts the requester. An offer cannot be sent to your own need or to a closed need. No contact details are shared by this action.

Offers are now recorded separately from messages. One listing can have one open community offer at a time, so an offered item is removed from the offer picker for other needs. The offering member can withdraw it from **Your open offers**; this sends a message to the requester and releases the item. Closing a community need also releases its open offers. The migration imports earlier message-only offers for still-open needs when the original message and participants match.

The `AddCommunityItemRequests` migration adds a separate table linked to the existing users and item categories. Existing listings and transactions are unaffected.

## Try it locally

1. If the development database does not yet have `AddCommunityItemRequests`, apply migrations explicitly with `dotnet ef database update --project backend/ShareCircle.Infrastructure/ShareCircle.Infrastructure.csproj --startup-project backend/ShareCircle.API/ShareCircle.API.csproj -- --environment Development`. Then restart the API. Keep the PostgreSQL container running; do not reset its volume.
2. Open the frontend and select **Community needs** in the navigation.
3. Browse as a visitor, then log in and post a request using a category, item name, description, and city. Avoid contact details in the text.
4. Search for that item. Use **Close request** to remove it from public results, then **Reopen request** to show it again.
5. Sign in as a different member who has an available listing. Select **Offer an item** on the need, choose the listing, write a message, and send it. The requester should receive a message notification and can continue the conversation privately.
6. If the offering member does not yet have a listing, select **Item not listed yet? List it first**. After creating the listing, the board returns to the need with the new item selected for the offer.
7. After both members agree in Messages, the requester opens the offered listing and sends the normal borrowing, donation, or exchange request. The owner approves it, and both complete the existing handover steps. A message alone does not reserve or transfer an item.
8. Check that an item in **Your open offers** is absent from another need's item picker. Use **Withdraw offer** to release it if the offer is no longer valid.

Administrators can hide and restore community requests from the administration page with an audit reason. Hidden requests are removed from public discovery and cannot receive offers. The author can still see the request and its moderation status privately.
