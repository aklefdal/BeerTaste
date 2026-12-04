## Why

The admin dashboard has a "Taster links" section that repeats the taster list with long scoring URLs, an "Open as" link, a send button and a folded QR code per taster. It sits oddly on the dashboard now that tasters are managed on the Tasters page, and the long URLs take a lot of space without being useful. When a taster comes over with their phone because they lost their link, the admin needs one click to a QR code large enough to scan, not a small QR code under a fold.

## What Changes

- The Tasters page gets the taster link controls, for admins of the event only, as icons in each taster's action cell:
  - **Copy link**: an icon button that copies the taster's scoring URL to the clipboard. The URL itself is not shown.
  - **Show QR code**: an icon link to a new admin-only page with a large QR code of the taster's scoring link and the taster's name, sized to be scanned from a laptop screen by a phone.
  - **Send link by email**: an icon button that emails that taster their link (only in `Setup`/`Scoring`, only when email is configured and the taster has an email address).
- The Tasters page gets a "Send links by email to all tasters" button for admins, with the same confirmation step as today (count, names without email), shown on the Tasters page.
- The send-links endpoint (`POST /{guid}/admin/send-links`) redirects back to the Tasters page (with the sent/failed notice, scrolled to the taster's row for a single send) instead of the dashboard.
- New admin-only endpoint `GET /{guid}/admin/taster-qr?name={name}` for the large taster QR code.
- **BREAKING (UI)**: the dashboard's "Taster links" section is removed, including the visible URLs, the "Open as {name}" links and the per-taster QR codes. The admin can still open the scoring page by scanning the QR code or pasting the copied link; scores can be corrected in the dashboard's score matrix.
- The dashboard's link to the Tasters page is renamed to say it also holds the taster links. The signup QR section stays on the dashboard.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `scoring-admin`: "Open as taster" is removed; "Distributing taster links" and "Emailing taster links" move from the dashboard to the Tasters page (copy icon instead of a visible URL, large QR code page); "Dashboard links to taster editing" no longer requires a taster links section on the dashboard.
- `taster-editing`: the Tasters page shows the taster link controls to admins of the event; "Taster changes are visible at once" now checks the new taster's link on the Tasters page instead of the dashboard.

## Impact

- `BeerTaste.Web/templates/TastersView.fs`: link icons in the action cell, send-to-all button and confirmation, action column for admins in every state.
- `BeerTaste.Web/templates/AdminView.fs`: remove `tasterLinks` and the `SendLinks` confirmation; add the large taster QR view.
- `BeerTaste.Web/templates/Icons.fs`: copy, QR code and mail icons.
- `BeerTaste.Web/Program.fs`: `renderTasters` gets the link data (base URL, email enabled, confirmation), `postAdminSendLinks` redirects to and confirms on the Tasters page, new `adminTasterQr` handler and route.
- `BeerTaste.Web/wwwroot/js/`: copy-to-clipboard script usable on the Tasters page with icon buttons.
- `BeerTaste.Web/Localization.fs`: new and removed strings (English and Norwegian).
- No changes to `BeerTaste.Common`, storage or the scoring page.
