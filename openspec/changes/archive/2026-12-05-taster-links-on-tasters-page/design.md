## Context

The dashboard (`AdminView.fs`) has a `tasterLinks` section: a table with each taster's full scoring URL in a read-only input, a "Copy link" button, an "Open as {name}" link, a "Send by email" form and a `<details>` with a 220 px QR code, plus a "Send links to all" button with a confirmation step (`AdminConfirm.SendLinks`). `postAdminSendLinks` redirects to `/{guid}/admin?notice=…#taster-links` and renders the confirmation with `renderAdmin`.

The Tasters page (`TastersView.fs`) already has an icon-based action column for admins (`Icons.fs`, `.edit-table` in `main.css`), row ids `taster-{index}`, and `renderTasters`/`tasterRowMode` in `Program.fs`. It reads tasters from `DataCache`; `Taster.Token` is part of the record. It has no JavaScript today. The action column is only rendered when the state allows edit or add/remove, so in `Presented` there is none.

The large signup QR page (`AdminView.signupQrView`, `GET /{guid}/admin/signup-qr`) is the pattern for a large QR code.

## Goals / Non-Goals

**Goals:**
- All per-taster link controls (copy, large QR, email) and "send to all" live on the Tasters page, for admins of the event only.
- The URL is never shown as text; copying is one click.
- A large, scannable QR code per taster, one click away.
- The dashboard loses the taster links section and "Open as".

**Non-Goals:**
- No change to tokens, the scoring page, signup or email content.
- The signup QR section stays on the dashboard.
- No changes to `BeerTaste.Common`.

## Decisions

### Link icons in the existing action column
Viewing rows of admins get, after edit/delete: copy (button), QR code (link), email (small form with an icon submit button). Order: copy, QR, email, then edit, delete — the link actions are what the admin uses during the event. Edit and confirm-remove rows show only their own controls.
The action column is rendered for every admin (`adminForms.IsSome`) in every state, since copy and QR are useful in all states; edit/delete stay gated by `TasterEdits`. Tasters without a token get no copy/QR icon; tasters without an email (or when sending is not allowed or email is not configured) get no email icon.
*Alternative:* a separate "Link" column. Rejected: the table is already wide on phones and the action column is the established place for icons.

### Link data passed to the view as a record
`TastersView.view` gets a `links: TasterLinks option` (Some only for admins): `{ BaseUrl: string; EmailEnabled: bool; ConfirmSendAll: (int * string list) option }`. Scoring URLs are built in the view as `{BaseUrl}/score/{token}`, as on the dashboard today. `TastersView.fs` compiles before `AdminView.fs`, so `canSendLinks` moves from `AdminView` to `TastersView` (it is no longer used by the dashboard), and `postAdminSendLinks` uses `TastersView.canSendLinks`.
*Alternative:* extend `AdminForms`. Rejected: `AdminForms` is shared with the event and Beers pages, which do not need taster link data.

### Large taster QR page by name, not by token
`GET /{guid}/admin/taster-qr?name={name}` wrapped in `requireAdmin`; the handler reads the tasters from storage, finds the name exactly, and renders `AdminView.tasterQrView` (same CSS as `signupQrView`: QR `min(75vh, 90vw)`, the taster name as heading, a "Back to tasters" link to `/{guid}/tasters#taster-{index}`). The URL text is not shown. Responses set `Cache-Control: no-store` and `Referrer-Policy: no-referrer`, as the page encodes a secret. Unknown name → 404 page; taster without token → message page.
*Alternative:* `/{guid}/admin/taster-qr/{token}`. Rejected: puts the secret in the URL, browser history and server logs.

### Send links: Tasters page as the return target
`postAdminSendLinks` keeps its route and form fields (`taster`, `confirm`), but:
- redirects to `/{guid}/tasters?notice=…` — for one taster with `#taster-{index}` of that taster, for all to `#send-links`;
- for "send to all" without `confirm=yes` renders the Tasters page with `ConfirmSendAll = Some(count, withoutEmail)` instead of `renderAdmin`.
The existing `linkssent` notice with `sent`/`failed` query values is reused (`noticeFromQuery` already handles it). The confirmation is shown above the table in an `.admin-confirm` alertdialog with a confirm button and a cancel link back to `/{guid}/tasters`. The send-to-all button sits below the table, next to "Add taster", in a block with id `send-links`.
`AdminConfirm.SendLinks` and `tasterLinks` are removed from `AdminView`.

### Copy with a shared script and icon feedback
Move the copy handler from `admin.js` into `wwwroot/js/copy.js`, loaded by the dashboard (signup link copy) and, for admins, by the Tasters page. For icon buttons it swaps the icon for a check mark and sets `aria-label`/`title` to "Copied" for 2 s, then restores them; for text buttons it keeps swapping the text. The copy button gets class `js-only` and is hidden without JavaScript (`html:not(.js) .js-only { display: none }`), since it cannot work there; the QR icon is the no-JS way to hand over a link. `copy.js` adds the `js` class to `<html>` itself.
*Alternative:* show the URL in a `title` attribute as a fallback. Rejected: the user does not want the link visible.

### Icons
Add `Icons.copy` (two overlapping rectangles), `Icons.qrCode` (QR-like squares) and `Icons.mail` (envelope). The copy button holds two SVGs: the copy icon and the check mark (`Icons.save`) in a `span.copied-icon`; CSS shows the check mark only while the button has class `copied`, so `copy.js` only toggles a class and the labels (from `data-copied-text`). The QR link is an `Icons.iconLink`; the email control is a `form` with hidden `taster` and an `Icons.iconButton`.

### Translations
New: `CopyLinkOf: string -> string` ("Copy link of {name}"), `ShowQrCodeOf: string -> string` ("Show QR code of {name}"), `SendLinkByEmailTo: string -> string` ("Email link to {name}"), `ScanToScore` (heading text on the large QR page, e.g. "{name}: scan to score"), `BackToTasters`, renamed dashboard link text `EditTastersLink` → "Tasters and links" / "Smakere og lenker". Removed when unused: `TasterLinks`, `OpenAs`, `ShowQrCode`, `NoLink`, `NoEmailAddress`, `SendLinkByEmail`, `CopyLink` (still used by the signup section — keep).

## Risks / Trade-offs

- [The Tasters page reads tasters from the cache, so a token could be stale] → Tokens only change on add/remove/rename, which already call `dc.Invalidate`; the QR page reads from storage.
- [The Tasters page HTML now contains secret URLs for admins] → It is already `no-store` for admins; the links are only rendered when `adminForms` is `Some`; tokens never appear in the page URL.
- [Admins who relied on "Open as" lose a shortcut] → Copy link and paste, or scan the QR code; score corrections in the matrix.
- [Copy needs JavaScript and the Clipboard API (secure context)] → The site runs on HTTPS; without JS the copy icon is hidden and the QR page still works.

## Migration Plan

UI only; deploy as usual. No data changes. Rollback by reverting the commit.

## Open Questions

None.
