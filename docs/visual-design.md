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

## Comparing palettes locally

Run `npm run dev` in `frontend` and open `http://localhost:5173`. Select
**Preview colors** in the bottom-left corner, then switch among Forest, Warm
Ivory, Coastal Teal, and Slate + Sage. Browse the listing, community, and account
pages with each palette. A page refresh resets the preview to Forest. The
switcher appears only in the development build; it is not part of the production
interface. The existing Forest design is also preserved by the Git tag
`theme/forest-v1-2026-12-19`.
