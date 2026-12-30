# ShareCircle - Functional Requirements

## Project Overview

ShareCircle is a community-based sharing platform that enables
users to borrow, lend, donate and exchange everyday items.

## User Roles

### Guest
- Browse public listings.
- Search and filter items.
- View item details.
- Register and log in.

### Registered User
- Manage personal profile.
- Create and manage item listings.
- Borrow, lend, donate and exchange items.
- Communicate with other users.
- Submit reviews and reports.
- Manage personal activities.

### Administrator
- Manage users and categories.
- Moderate listings and reviews.
- Investigate reports.
- Suspend inappropriate accounts.
- Monitor platform statistics.

## Functional Requirements

| ID | Module | Requirement |
|---|---|---|
| FR01 | Authentication | Registration, login, JWT and refresh tokens |
| FR02 | User Profiles | Profile management and transaction history |
| FR03 | Item Management | Create, update and archive item listings |
| FR04 | Discovery | Search, filter and browse available items |
| FR05 | Borrowing | Request, approve, borrow and return items |
| FR06 | Donations | Request and receive donated items |
| FR07 | Exchanges | Propose and complete item exchanges |
| FR08 | Messaging | Direct communication between users |
| FR09 | Notifications | Transaction updates and reminders |
| FR10 | Reviews | Rate users after completed transactions |
| FR11 | Wishlist | Save and manage interesting listings |
| FR12 | Dashboard | Manage personal sharing activities |
| FR13 | Administration | Manage users, categories and reports |
| FR14 | Analytics | Display platform activity statistics |
| FR15 | QR Verification | Verify item handovers and returns |
| FR16 | Trust Score | Calculate community reputation |
| FR17 | Sustainability | Display estimated sharing impact |
| FR18 | Request Board | Publish requests for needed items |
| FR19 | Condition Passport | Record item condition before and after borrowing |

## Implementation checkpoint

The local demo implements authentication, public and member profiles, listings,
discovery, borrowing, donations, exchanges, messaging, in-app notifications,
reviews, wishlist, member and administrator dashboards, QR borrowing handover,
trust scores, sharing-impact counts, community requests, and item history.
See the [API endpoint map](../api-reference.md) and feature guides for the
verified behavior of each area.

Some original requirements remain partial or planned:

- FR09 provides in-app updates through polling; scheduled reminders are not built.
- FR13 supports member and listing moderation, with community request moderation.
  Category administration and reports or complaints intake are not built.
- FR17 shows activity-based sharing totals. It does not calculate estimated
  carbon savings.
- FR19 records listing, handover, return, and post-return condition history.
  A signed pre-handover condition assessment, damage disputes, and condition
  photos are not built.

Production signup also needs real email and SMS delivery. The current local
demo uses Mailpit and a Development-only simulated SMS sender.
