# ShareCircle - Database Design

## Database Technology

- Database: PostgreSQL 17
- ORM: Entity Framework Core
- Primary Keys: UUID
- Naming Convention: snake_case
- Timestamps: UTC
- Local Environment: Docker Compose

## Authentication Entities

| Entity | Main Attributes |
|---|---|
| Users | id, username, email, password_hash, is_suspended |
| Roles | id, name |
| UserRoles | user_id, role_id |
| UserProfiles | id, user_id, first_name, last_name, bio, city, profile_image_url |
| RefreshTokens | id, user_id, token_hash, expires_at, revoked_at |

ASP.NET Core Identity will manage authentication
and its supporting database tables.

## Item Management Entities

| Entity | Main Attributes |
|---|---|
| Categories | id, name, description, is_active |
| Items | id, owner_id, category_id, title, description, condition, listing_type, status, city, estimated_value |
| ItemImages | id, item_id, image_url, storage_key, is_primary, display_order |
| ItemAvailability | id, item_id, start_date, end_date, reason |

## Transaction Entities

| Entity | Main Attributes |
|---|---|
| BorrowRequests | id, item_id, borrower_id, start_date, end_date, status, message |
| BorrowingTransactions | id, borrow_request_id, item_id, lender_id, borrower_id, start_date, due_date, status, handed_over_at, returned_at, completed_at |
| DonationRequests | id, item_id, requester_id, donor_id, status, completed_at |
| ExchangeRequests | id, requester_id, receiver_id, requested_item_id, offered_item_id, status, requester_confirmed_at, receiver_confirmed_at |

## Communication Entities

| Entity | Main Attributes |
|---|---|
| Conversations | id, item_id, created_at |
| ConversationParticipants | conversation_id, user_id, last_read_at |
| Messages | id, conversation_id, sender_id, content, created_at |
| Notifications | id, user_id, type, title, message, is_read |

## Community and Administration Entities

| Entity | Main Attributes |
|---|---|
| Reviews | id, reviewer_id, reviewed_user_id, transaction_reference, rating, comment |
| WishlistItems | id, user_id, item_id, created_at |
| Reports | id, reporter_id, reported_user_id, reported_item_id, reported_review_id, reason, status |

## Additional Feature Entities

| Entity | Main Attributes |
|---|---|
| HandoverVerifications | id, borrow_transaction_id, token_hash, verification_type, expires_at, verified_at |
| ItemRequests | id, user_id, category_id, title, description, requested_listing_type, city, status |
| ItemOffers | id, item_request_id, offered_item_id, offered_by, status |
| ConditionRecords | id, borrow_transaction_id, recorded_by, record_type, condition, notes |
| ConditionImages | id, condition_record_id, image_url, storage_key |

## Constraints

- Unique normalized email and username.
- Foreign key integrity.
- Unique wishlist item per user.
- Valid review ratings.
- Valid borrowing date ranges.
- One transaction per approved borrowing request.
- Prevent overlapping approved reservations.
- Prevent conflicting donation and exchange approvals.
- Preserve completed transaction history.

## Database Design Decisions

- Use a common Items table for all listing types.
- Maintain separate borrowing, donation and exchange workflows.
- Use UUID identifiers.
- Store hashed refresh and verification tokens.
- Calculate reputation and sustainability metrics from
  existing transaction data where possible.
- Use database transactions for critical operations.

## Current Status

PostgreSQL is running successfully through Docker Compose.

The authentication and initial item catalog schemas are implemented with EF Core
migrations. The current item tables are `ItemCategories`, `ItemListings`,
`ListingPhotos`, and `WishlistEntries`. The last two tables use a listing ID
foreign key and a composite `(UserId, ListingId)` key respectively.

`AspNetUsers` also has optional public display name, bio, and city fields.
These are separate from registration name, email, and phone details.

The logical tables above describe later milestones as well. The current
`ListingPhotos` table stores one sanitized PNG cover photo per listing in
PostgreSQL. Availability calendars, transactions, and public profiles remain
planned. See [Item Listings and Wishlist](../item-listings.md) for the current API.

This document represents the initial logical design and
will be refined during development.
