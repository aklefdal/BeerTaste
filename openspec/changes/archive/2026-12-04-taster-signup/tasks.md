# Tasks

## 1. Common: validation and state rules

- [x] 1.1 Add `TasterFieldError` DU and pure `Tasters.validateName`, `validateEmail`, `validateBirthYear currentYear`, `validateSignup` (all required) and `validateDetails` (email/birth year optional) in `BeerTaste.Common/Tasters.fs`. Verify with new `TastersTests` cases: trimming, 40-char limit, forbidden `| / \ # ?` and control chars, email shape, years 1899/1900/current/current+1.
- [x] 1.2 Add `Tasters.nameTaken` and `Tasters.findByEmail` (case-insensitive, trimmed) and verify them with `TastersTests` ("Ola" vs " ola ", email case).
- [x] 1.3 Add `TasterEdits.canEdit` (Setup/Scoring/Closed) and `TasterEdits.canAddOrRemove` (Setup only) in `ScoringState.fs` and verify every state in `ScoringStateTests`.

## 2. Common: storage operations

- [x] 2.1 Add `Tasters.addTaster` (new token, `AddEntity` taster row, upsert token row, 409 → name-taken error) and `Tasters.removeTaster` (delete taster and token rows). Verify by building and with a unit test of the entity produced for the new taster (token set, email and birth year stored).
- [x] 2.2 Add pure `Scores.renamePlan oldName newName scores` that returns the rows to add and delete, and verify in `ScoresTests` that values and empty entries are kept, nothing is left under the old name, and other tasters' scores are untouched.
- [x] 2.3 Add `Tasters.updateTaster` / `renameTaster` following design Decision 3 (scores in partition transactions chunked at 100 actions, then the taster row add+delete transaction, then the token row upsert; a same-name edit becomes a replace that keeps the token; leftover old-name scores are moved on retry). Verify with `dotnet build` and a `TastersTests` case for the rebuilt taster entity keeping its token.
- [x] 2.4 Run `dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj` and verify all tests pass.

## 3. Web: signup page

- [x] 3.1 Add English and Norwegian strings to `Localization.fs`: signup heading/labels/button, the field error messages, registration closed, name taken, check your email, registered (sent/failed) notices, and `SignupEmailSubject`/`SignupEmailBody`. Verify that it builds (the record forces both languages).
- [x] 3.2 Create `templates/SignupView.fs` on `ScoringLayout` (form with visible labels, `inputmode`/`autocomplete` hints, antiforgery input, per-field errors, kept values; closed view; check-email view) and add it to `BeerTaste.Web.fsproj`. Verify by building.
- [x] 3.3 Add `GET` and `POST /{guid}/join` handlers in `Program.fs`: 404 for an unknown or invalid GUID, the state check, validation, the name-taken check, the duplicate-email resend, `addTaster`, the confirmation email and `dc.Invalidate`, then a 303 to `/score/{token}?registered=sent|failed`. Register the routes before `/{%s}`. Verify manually with `dotnet run`: register in Setup, see the redirect, get the email; a duplicate name shows the error; registering again with the same email shows the check-email page and sends the link; in Scoring the page is closed.
- [x] 3.4 Show the registered notice in `ScoringView.fs` (from the `registered` query value) and verify manually that it appears after signup and not when the plain link is opened.
- [x] 3.5 Verify the signup page at 320 px width with JavaScript disabled (browser dev tools): no horizontal scroll, controls ≥ 56 px, signup completes.

## 4. Web: admin dashboard

- [x] 4.1 Replace `renderAdmin`'s optional confirmation parameters with an `AdminConfirm` DU and verify that finish/send-links/send-results confirmations still work (manual check plus build).
- [x] 4.2 Add the Signup section (Setup only) to `AdminView.fs` with a QR code for `/{guid}/join`, a copyable link and a link to the large view, and add `GET /{guid}/admin/signup-qr` behind `requireAdmin`. Verify manually: the section shows only in Setup, the QR scan opens the signup page, and a non-admin gets 401/403 on the large view.
- [x] 4.3 Add the per-taster edit form (`<details>`) and `POST /{guid}/admin/taster` using `validateDetails`, `TasterEdits.canEdit`, the uniqueness check and `updateTaster`/`renameTaster`, with `?notice=` codes and translations. Verify manually: an email fix in Setup; a rename in Scoring keeps the scores and the scoring link greets the new name; a duplicate name and a bad year are refused; Presented is refused.
- [x] 4.4 Add Remove (Setup only) with a confirmation step via `POST /{guid}/admin/remove-taster`. Verify manually: the confirm box names the taster, the removed taster's link gives 404 "link not valid", and the button is not offered in Scoring (a forced POST is refused).

## 5. Docs and integration

- [x] 5.1 Update `CLAUDE.md` and `.github/copilot-instructions.md` (new routes `/{guid}/join`, `/{guid}/admin/taster|remove-taster|signup-qr`, the single-taster functions in Common, and the warning that the Console Tasters push replaces web signups). Verify that both files describe the same thing.
- [x] 5.2 Run `.\Format.ps1`, then `.\Check-Format.ps1`, `dotnet build` and `dotnet test`, and verify all pass.
- [x] 5.3 End-to-end check with `dotnet run`: create an event in Setup, have 2 guests sign up via QR, rename one, remove a third, open scoring, score as the renamed taster, finish and present, and check that the results show the new name.

## Workflow follow-up

- Archive the change after review (`/openspec-archive-change`), which syncs the delta specs into `openspec/specs/`.
