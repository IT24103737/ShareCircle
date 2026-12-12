# ShareCircle - Entity Relationship Diagram

## Core Database Relationships

```mermaid
erDiagram
    USERS ||--o| USER_PROFILES : has
    USERS ||--o{ REFRESH_TOKENS : receives
    USERS ||--o{ USER_ROLES : assigned
    ROLES ||--o{ USER_ROLES : contains

    USERS ||--o{ ITEMS : owns
    CATEGORIES ||--o{ ITEMS : categorizes
    ITEMS ||--o{ ITEM_IMAGES : contains
    ITEMS ||--o{ ITEM_AVAILABILITY : has

    ITEMS ||--o{ BORROW_REQUESTS : receives
    USERS ||--o{ BORROW_REQUESTS : submits
    BORROW_REQUESTS ||--o| BORROWING_TRANSACTIONS : creates
    ITEMS ||--o{ BORROWING_TRANSACTIONS : reserved_for
    USERS ||--o{ BORROWING_TRANSACTIONS : lends
    USERS ||--o{ BORROWING_TRANSACTIONS : borrows

    ITEMS ||--o{ DONATION_REQUESTS : receives
    USERS ||--o{ DONATION_REQUESTS : requests
    USERS ||--o{ DONATION_REQUESTS : donates

    USERS ||--o{ EXCHANGE_REQUESTS : proposes
    USERS ||--o{ EXCHANGE_REQUESTS : receives
    ITEMS ||--o{ EXCHANGE_REQUESTS : offered
    ITEMS ||--o{ EXCHANGE_REQUESTS : requested
```

## Communication and Community Relationships

```mermaid
erDiagram
    USERS ||--o{ CONVERSATION_PARTICIPANTS : joins
    CONVERSATIONS ||--o{ CONVERSATION_PARTICIPANTS : contains
    CONVERSATIONS ||--o{ MESSAGES : contains
    USERS ||--o{ MESSAGES : sends
    ITEMS o|--o{ CONVERSATIONS : relates_to

    USERS ||--o{ NOTIFICATIONS : receives
    USERS ||--o{ REVIEWS : writes
    USERS ||--o{ REVIEWS : receives

    BORROWING_TRANSACTIONS o|--o{ REVIEWS : supports
    DONATION_REQUESTS o|--o{ REVIEWS : supports
    EXCHANGE_REQUESTS o|--o{ REVIEWS : supports

    USERS ||--o{ WISHLIST_ITEMS : saves
    ITEMS ||--o{ WISHLIST_ITEMS : saved

    USERS ||--o{ REPORTS : submits
    USERS o|--o{ REPORTS : reported
    ITEMS o|--o{ REPORTS : reported
    REVIEWS o|--o{ REPORTS : reported
```

## Additional Feature Relationships

```mermaid
erDiagram
    BORROWING_TRANSACTIONS ||--o{ HANDOVER_VERIFICATIONS : verifies
    BORROWING_TRANSACTIONS ||--o{ CONDITION_RECORDS : tracks
    CONDITION_RECORDS ||--o{ CONDITION_IMAGES : contains

    USERS ||--o{ ITEM_REQUESTS : publishes
    CATEGORIES ||--o{ ITEM_REQUESTS : categorizes
    ITEM_REQUESTS ||--o{ ITEM_OFFERS : receives
    ITEMS ||--o{ ITEM_OFFERS : offered
    USERS ||--o{ ITEM_OFFERS : submits
```

## Relationship Notes

- A user can own multiple items.
- Each item belongs to one category.
- Each item can contain multiple images.
- One approved borrowing request creates one borrowing transaction.
- Each review must reference exactly one completed transaction.
- Users can participate in multiple conversations.

This is the initial logical ER diagram.
Physical database relationships will be refined
during EF Core implementation.