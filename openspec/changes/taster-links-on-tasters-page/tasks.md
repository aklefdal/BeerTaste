## 1. Icons, translations and script

- [ ] 1.1 Add `Icons.copy`, `Icons.qrCode` and `Icons.mail` (inline SVG, same style as the existing icons)
- [ ] 1.2 Add translations in English and Norwegian: `CopyLinkOf`, `ShowQrCodeOf`, `SendLinkByEmailTo`, `ScanToScore`, `BackToTasters`; change `EditTastersLink` to "Tasters and links" / "Smakere og lenker"
- [ ] 1.3 Create `wwwroot/js/copy.js` (adds `js` class to `<html>`; copies `data-copy` to the clipboard; for icon buttons toggles class `copied` and swaps `aria-label`/`title` to `data-copied-text` for 2 s, for text buttons swaps the text) and remove the copy handler from `admin.js`
- [ ] 1.4 Add CSS in `main.css`: `html:not(.js) .js-only { display: none }`, `.icon-button .copied-icon` hidden unless the button has class `copied` (then the copy icon is hidden)

## 2. Tasters page

- [ ] 2.1 Move `canSendLinks` from `AdminView` to `TastersView`; add the `TasterLinks` record (`BaseUrl`, `EmailEnabled`, `ConfirmSendAll: (int * string list) option`) and a `links: TasterLinks option` parameter to `TastersView.view`
- [ ] 2.2 Render the action column for every admin of the event in every state; in viewing rows add copy (`js-only` button with `data-copy`), QR code link (`/{guid}/admin/taster-qr?name={escaped name}`) and, when email is enabled, `canSendLinks` and the taster has an email, an email icon form posting to `/{guid}/admin/send-links`; no link icons for tasters without a token; edit and confirm-remove rows unchanged
- [ ] 2.3 Below the table (block with id `send-links`, next to "Add taster"): "Send links by email to all tasters" button when email is enabled and `canSendLinks`; the "email not configured" message when email is not configured
- [ ] 2.4 Show the send-to-all confirmation (`ConfirmSendAll`) above the table as an `.admin-confirm` alertdialog with the count, the names without email, a confirm button (`confirm=yes`) and a cancel link to `/{guid}/tasters#send-links`
- [ ] 2.5 Load `/js/copy.js` on the Tasters page for admins only

## 3. Large taster QR page

- [ ] 3.1 Add `AdminView.tasterQrView` (taster name and `ScanToScore` heading, QR `min(75vh, 90vw)`, no URL text, "Back to tasters" link to `/{guid}/tasters#taster-{index}`)
- [ ] 3.2 Add handler `adminTasterQr` in `Program.fs` wrapped in `requireAdmin`: read tasters from storage, exact name match from `?name=`, 404 for an unknown name, message page for a taster without token; set `Cache-Control: no-store` and `Referrer-Policy: no-referrer`
- [ ] 3.3 Register the route `GET /{guid}/admin/taster-qr`

## 4. Send links endpoint and dashboard

- [ ] 4.1 `renderTasters` builds `TasterLinks` for admins (base URL, `WebEmail` config, confirmation) and takes the confirmation as an argument
- [ ] 4.2 `postAdminSendLinks`: redirect notices to `/{guid}/tasters?notice=…` (`#taster-{index}` for one taster, `#send-links` for all) and render the Tasters page with `ConfirmSendAll` instead of `renderAdmin` for an unconfirmed send-to-all
- [ ] 4.3 Remove `tasterLinks`, `sendLinksForm`, `AdminConfirm.SendLinks`, the `.taster-link`/`.qr` styles that are no longer used, and the "Open as" link from `AdminView`; load `copy.js` on the dashboard (signup link copy) next to `admin.js`
- [ ] 4.4 Remove translations that are no longer used (`TasterLinks`, `OpenAs`, `ShowQrCode`, `NoLink`, `NoEmailAddress`, `SendLinkByEmail`)

## 5. Docs and verification

- [ ] 5.1 Update `CLAUDE.md` and `.github/copilot-instructions.md` (routes: `taster-qr`; send-links redirects to the Tasters page; dashboard no longer has taster links; Tasters page has copy/QR/email icons for admins)
- [ ] 5.2 Run `.\Format.ps1`, `dotnet build` and `dotnet test`
- [ ] 5.3 Check manually as admin: copy icon copies and confirms; QR icon opens the large page and a phone opens the scoring page; email one taster and send to all (confirm step) land back on the Tasters page with the notice; no link icons for visitors or in edit rows; no email icons in `Closed`/`Presented`; copy icon hidden without JavaScript; dashboard has no taster links section
