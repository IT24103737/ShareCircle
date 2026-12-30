# Item Listings and Wishlist

This guide describes the first item discovery implementation on
`feature/item-listings`. Run PostgreSQL, the API, and Vite with the commands in
the [README](../README.md#local-setup). The frontend is at
[localhost:5173/listings](http://localhost:5173/listings).

## Try it locally

1. Log in with a verified ShareCircle account.
2. Open **List an item**. For example, choose **Tools & DIY**, enter
   **Cordless drill**, select **Borrow**, and enter your city. Use a description
   without an address, phone number, or other private contact information.
3. Create the listing. It should appear in **My listings** and public browsing.
   On wide screens, the listing cards use four compact columns; they reduce to
   fewer columns on smaller screens.
4. Open **Edit your listing** to add or replace a cover photo. The browser
   accepts JPG, PNG, or WebP and prepares a PNG for upload.
5. Open **Edit public profile** from your dashboard. Add a public display name,
   short bio, and city. Open the public member page to review exactly what
   visitors can see. Leaving those fields blank uses the generic name
   **ShareCircle member** and hides the optional text.
6. Open another user's public listing and choose **Save to wishlist**. Your
   own listings cannot be saved to your wishlist.
7. In **My listings**, archive an item you still own, then choose **Relist**.
   The same listing, details, and cover photo become public again. Items
   transferred through a completed donation or exchange cannot be relisted by
   the former owner.

After pulling backend changes or applying the migrations, restart the API
PowerShell process with **Ctrl+C**, then run
`dotnet run --project backend/ShareCircle.API --launch-profile http` from the
repository root. Keep the terminal open while using the frontend.

## API

| Method | Path | Access | Purpose |
|---|---|---|---|
| GET | `/api/categories` | Public | Active categories |
| GET | `/api/listings` | Public | Search, filter, and paginate listings |
| GET | `/api/listings/{id}` | Public | Listing details |
| GET | `/api/listings/{id}/photo` | Public | Current cover photo |
| GET | `/api/users/{id}/profile` | Public | Limited member profile |
| GET | `/api/users/me/public-profile` | Signed in | Own public fields |
| PUT | `/api/users/me/public-profile` | Signed in | Edit own public fields |
| GET | `/api/listings/mine` | Signed in | Own listings, including archived items |
| POST | `/api/listings` | Signed in | Create a listing |
| PUT | `/api/listings/{id}` | Owner | Edit a listing |
| DELETE | `/api/listings/{id}` | Owner | Archive a listing |
| POST | `/api/listings/{id}/restore` | Owner | Relist an owner-archived item |
| PUT | `/api/listings/{id}/photo` | Owner | Upload or replace a PNG cover photo |
| DELETE | `/api/listings/{id}/photo` | Owner | Remove the cover photo |
| GET | `/api/wishlist` | Signed in | View saved public listings |
| GET | `/api/wishlist/{id}` | Signed in | Check saved status |
| PUT | `/api/wishlist/{id}` | Signed in | Save another user's public listing |
| DELETE | `/api/wishlist/{id}` | Signed in | Remove a saved listing |

The listing query accepts `search`, `categoryId`, `ownerId`, `listingType`, `city`,
`isAvailable`, `page`, and `pageSize`. Owner and wishlist pages accept `page`
and `pageSize`. Page size is limited to 100.

## Data and access rules

The API derives the owner from the validated JWT. It does not accept an owner
ID from listing forms. Public results contain listing fields and city, not
private contact details. Archived listings, inactive categories, and disabled
or unverified owners are excluded from public results. Wishlist pages apply the
same public visibility rule. Database constraints prevent duplicate wishlist
entries. Listing edits and photo changes use PostgreSQL row concurrency checks.
Owner listing results identify whether an archived item can be relisted.
The API checks completed donation and exchange records before restoration, so
transferred items stay archived under the former owner. An inactive category
also blocks relisting until the category is active again.

Public profile responses contain only the member's chosen display name, bio,
city, join date, and public listing count. Registration name, email, phone,
password data, and roles are not returned. Profiles of disabled or unverified
accounts are hidden. Members edit only their own public fields.

The backend accepts a PNG cover photo up to 5 MB and checks its dimensions,
chunk structure, and CRC values. It removes metadata chunks before storage.
The browser converts JPG and WebP files to PNG first. Photo responses use
`image/png`, `X-Content-Type-Options: nosniff`, and `Cache-Control: no-store`.

Listings support one cover photo. Borrowing, donation and exchange requests,
reviews and ratings are implemented in their own feature areas. An availability
calendar interface and multiple photo galleries are outside the current local demo.

## Verification

From the repository root, run `dotnet test backend/ShareCircle.slnx` against
the configured `sharecircle_test` database. From `frontend`, run `npm test`,
`npm run lint`, and `npm run build`. Integration tests cover ownership,
visibility, archive behavior, wishlist isolation, photo metadata removal, and
public profile privacy.
