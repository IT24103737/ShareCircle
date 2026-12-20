# ShareCircle visual design

The interface uses a dark forest base with layered green surfaces, warm ivory
text, mint actions, and a restrained warm accent for section labels. The theme
is defined in `frontend/src/index.css`; new screens should use these variables
instead of adding near-duplicate colors.

| Token | Use |
|---|---|
| `--page-bg` | Page background |
| `--surface` and `--surface-raised` | Cards and grouped controls |
| `--field-bg` | Inputs, selects, and textareas |
| `--line` | Borders and dividers |
| `--text` and `--muted` | Primary and supporting text |
| `--mint` and `--mint-strong` | Main actions, links, and focus |
| `--warm` | Small section labels |

Keep the dark theme readable: use the light text tokens on dark surfaces, retain
visible keyboard focus, and check layouts at desktop and phone widths. The
marketplace, community board, borrowing, messages, profiles, dashboards,
notifications, and landing page share the new palette. Visual review of every
authenticated flow is still part of the predeployment quality pass.

## User appearance setting

Select **Appearance** in the bottom-left corner to switch between Forest (dark)
and Slate + Sage (light). The selection is saved in that browser's local storage
and applies across the public and signed-in pages. New browsers start in Forest.
Warm Ivory and Coastal Teal are no longer available. The design before this
change is preserved by the Git tag `theme/forest-v1-2026-12-19`.

The current brand direction is **Sprout Circle**: an open circle flowing into a
leaf, with a serif "Share" and a clean sans-serif "Circle". Two alternatives,
Linked Neighbors and Passing Hands, are shown in `docs/brand-concepts.svg`.

The landing page uses full-width soft shading and a sparse illustration of
connected item tiles. The previous botanical version is preserved in Git as
`design/botanical-market-v1`.

## Navigation and card scale

The shared marketplace navigation marks the current section with an underline
on desktop and a selected row in the phone menu. React Router supplies
`aria-current="page"` for screen readers; reduced-motion settings remove the
underline animation. Community needs use four columns on wide screens, while
borrowing, donation, exchange, and conversation cards use three. All reduce to
fewer columns as the screen narrows, keeping forms usable on phones.

Marketplace pages use connected paths and item tiles at the page edges over
a diagonal shade from one corner to the other. The colors are tuned for Forest
and Slate + Sage. Dashboard and administration pages use the same illustration
with soft green shading behind the open side. The illustration fades at its
inner edges so the paths dissolve toward the center of the screen. It is
decorative and does not affect controls. The header keeps Browse,
Community needs, My listings, Requests, and Exchanges visible; a profile menu
groups Dashboard, Edit profile, Donations, Messages, and Wishlist. About us and
Contact us are public pages. Contact shows the dedicated public support address
and opens a preaddressed Gmail draft for technical reports. The email address
also works as a standard mail link for visitors who use another mail app.
Conversation cards show the last message time, or the thread start time before
anyone has sent a message. The landing page uses matching action buttons and a
compact system sans-serif tagline.
