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
