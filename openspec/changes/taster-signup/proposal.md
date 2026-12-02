# Proposal

## Why

Today every taster has to be typed into the Excel workbook and pushed with the Console before the tasting. That is slow at the door and a step away from the web-only, Kahoot-style tasting in `PLAN.md` (task 8, "Taster Self-Registration"). Guests should be able to scan a QR code, register themselves and land straight on their personal scoring page. The admin keeps control over names and contact details.

## What Changes

- New public signup page per event (`/{beerTasteGuid}/join`). A guest enters name, email address and birth year. The page works without JavaScript and uses the scoring page's mobile-first, accessible layout.
- Signup is only open while the event is in `Setup`. In any other state the page says that registration is closed.
- A successful signup creates the taster with a new secret scoring token and redirects at once to their personal scoring page. The page already says "scoring has not started yet" in `Setup`, and now also shows a short "you are registered" confirmation.
- A confirmation email with the same personal scoring link is sent right after signup. If sending fails or email is not configured, the signup still succeeds and the page says so (bookmark this page).
- Duplicates: a name that is already taken in the event is rejected with a request to pick another name. An email address that is already registered in the event does not create a second taster: the existing link is emailed to that address again, and the page says to check your email. The link is not shown on screen, so typing in someone else's address does not give access to their page.
- The admin dashboard gets a "Signup" section, shown in `Setup`: the signup QR code, a copyable signup link, and a large QR view for showing on a projector or TV.
- The admin can edit a taster's name, email address and birth year from the dashboard in `Setup`, `Scoring` and `Closed` (not `Presented`). A rename keeps the taster's scoring link and moves their scores to the new name.
- The admin can remove a taster from the dashboard, only in `Setup`, after a confirmation. The removed taster's link stops working.
- Opening scoring works as today, with the tasters who have registered.
- The Console is unchanged: pushing the Tasters sheet in `Setup` still replaces all tasters, including those who registered on the web. The proposal notes this as a known risk; no Console change is part of this change.

## Capabilities

### New Capabilities
- `taster-signup`: public self-registration of tasters for an event through a signup link or QR code. Covers the form, validation, duplicate handling, when signup is open, the redirect to the personal scoring page and the confirmation email.

### Modified Capabilities
- `scoring-admin`: the dashboard shows the signup QR code and link, and lets the admin edit taster details (name, email, birth year) and remove tasters.
- `taster-scoring`: the token is kept when the admin renames a taster, and the scoring page shows a registration confirmation after signup.
- `tasting-lifecycle`: the rule that tasters are frozen after `Setup` is narrowed to Excel pushes and adding/removing tasters. Admin edits of taster details are allowed in `Scoring` and `Closed`, and a rename keeps all of the taster's scores.

## Impact

- **BeerTaste.Common**: `Tasters.fs` gets signup validation (name/email/birth year rules), single-taster add, update and remove functions, and rename (taster row, token row and score rows). Unit tests go in `BeerTaste.Tests/TastersTests.fs`.
- **BeerTaste.Web**: new GET/POST `/{guid}/join` handlers, new admin POSTs `/{guid}/admin/taster` (edit) and `/{guid}/admin/remove-taster`, an admin-only `/{guid}/admin/signup-qr` display page, and a new `SignupView.fs` template (based on `ScoringLayout`). `AdminView.fs` gets a Signup section and taster edit/remove forms; `ScoringView.fs` gets the registered notice. `Localization.fs` gets new English and Norwegian strings, including the confirmation email.
- **Storage**: no new tables. Writes use the existing `tasters`, `tastertokens` and `scores` tables, and every write invalidates `DataCache`.
- **Docs**: `CLAUDE.md` and `.github/copilot-instructions.md` list the new routes and the taster functions.
- **Console**: no code change. The risk that a Tasters push overwrites web signups is documented.
