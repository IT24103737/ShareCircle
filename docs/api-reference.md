# API endpoint map

The API runs at `http://localhost:5273` in local development. Vite forwards
`/api` from the frontend at `http://localhost:5173`. Interactive OpenAPI is
available only in Development at `/openapi/v1.json`. This page groups the
implemented routes; request shapes and workflow rules are in the linked guides.

| Area | Route prefix | Access | Guide |
|---|---|---|---|
| Registration, verification, login, recovery | `/api/auth` | Public entry points; verification uses onboarding token | [Authentication](authentication.md) |
| Browser cookie session | `/api/auth/browser` | Same-origin browser requests | [Authentication](authentication.md) |
| Categories | `/api/categories` | Public read | [Listings](item-listings.md) |
| Listings, photos, history | `/api/listings` | Public discovery; owner writes require login | [Listings](item-listings.md), [history](item-history.md) |
| Member profiles | `/api/users/{id}/profile` | Public read; own profile edits require login | [Listings](item-listings.md) |
| Borrowing and QR handover | `/api/borrowing` | Participants only | [Borrowing](borrowing.md), [QR](qr-handover.md) |
| Donations | `/api/donations` | Participants only | [Donations](donations.md) |
| Exchanges | `/api/exchanges` | Participants only | [Exchanges](exchanges.md) |
| Community needs and offers | `/api/community-requests` | Public board; member actions require login | [Community requests](community-requests.md) |
| Messages | `/api/messages` | Thread participants only | [Messaging](messaging.md) |
| Notifications | `/api/notifications` | Recipient only | [Notifications](notifications.md) |
| Reviews | `/api/reviews` | Public member reviews; eligible member writes | [Reviews](reviews.md) |
| Wishlist | `/api/wishlist` | Signed-in member only | [Listings](item-listings.md) |
| Member and admin dashboards | `/api/dashboard` | Member; admin routes require Admin role | [Dashboard](member-dashboard.md) |
| Moderation | `/api/moderation` | Admin role only | [Moderation](moderation.md) |

All private requests use the JWT bearer token, except the browser session
endpoints, which use a secure refresh cookie. The API checks ownership and
participant access in the backend; hiding controls in the UI is not an access
control. The Development OpenAPI document is the source for exact request and
response schemas.
