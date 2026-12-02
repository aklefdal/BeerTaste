# Design

## Context

- Tasters are keyed by **name**. In `tasters` the PartitionKey is the event GUID and the RowKey is the name. In `scores` the RowKey is `BeerId|TasterName` and `TasterName` is also stored as a property. In `tastertokens` the PartitionKey is the token and the row holds `BeerTasteGuid` and `TasterName`. There is no taster GUID, and this change does not add one (decided with the user). A rename therefore rewrites rows.
- Today the only way tasters are written is `Tasters.replaceTasters`, a full replace from the Console. There is no single-taster add, update or remove.
- The scoring page (`/score/{token}`, `ScoringView.fs` + `ScoringLayout.fs`) already handles `Setup` ("scoring has not started yet"). It is no-JS-first, has no third-party scripts and sets the no-leak headers.
- The admin dashboard (`AdminView.fs`, handlers in `Program.fs`) already shows per-taster QR codes and links (`#taster-links`), and uses server-rendered confirmation steps through extra `renderAdmin` parameters, PRG redirects with `?notice=` codes, and `adminPost` (admin check + anti-forgery + event lookup).
- Email: `Email.sendEmail` sends one message. Message texts come from `Translations` in the Web project.

## Goals / Non-Goals

**Goals:**
- Pure, unit-tested validation and rename planning in Common. Web handlers stay thin.
- No new tables and no data migration. Old events are unaffected.
- Rename keeps everything that hangs off the name (token row, score rows) consistent.

**Non-Goals:**
- A stable taster GUID (see Decision 3).
- Rate limiting, CAPTCHA or a separate secret join code. The signup window is `Setup` only, and the admin can remove entries.
- Changing the Console. Its Tasters push still replaces everything (see Risks).
- Late signup during `Scoring` or adding tasters by hand from the dashboard. Both can come later.

## Decisions

### 1. Signup URL is `/{beerTasteGuid}/join`, with its own no-JS view on `ScoringLayout`
GET renders the form. POST validates the anti-forgery token, checks that the state is `Setup`, validates the input, checks for duplicates, writes, sends the email and then redirects with 303 to `/score/{token}?registered=sent|failed`. The `registered` query value only switches the confirmation notice in `ScoringView`. It holds no data, so a shared or reloaded URL shows nothing sensitive. The join page has no secret, but reusing `ScoringLayout` gives it the same accessible, mobile-first styling and keeps third-party scripts away from the page the guest is redirected to.
- *Alternative:* a separate secret join code in the URL. Rejected for now: the event GUID is already public on the homepage, and the `Setup`-only window plus admin removal is enough for a living-room event.

### 2. Validation as pure functions in `Tasters`
`Tasters.validateName`, `validateEmail`, `validateBirthYear (currentYear: int)` and `validateSignup currentYear name email birthYear : Result<Taster, TasterFieldError list>`, where the DU `TasterFieldError` covers missing, too long, bad characters, bad email, bad year, and so on. Web maps each error to a translated message. Admin edits use the same functions, but an empty email and birth year are allowed there (`validateDetails ~requireContact:false`). Name characters `| / \ # ?` and control characters are banned: `|` is the score RowKey separator and the others are not allowed in Table Storage keys. Uniqueness is checked with `Tasters.nameTaken` and `Tasters.findByEmail`, both case-insensitive and trimmed, against `fetchTasters`.

### 3. Keep name as key; rename moves rows
`Tasters.renameTaster storage guid oldName (updated: Taster)` does the following, in this order:
1. **Scores**: read the event's scores for `oldName` and submit table transactions (same partition) that `Add` the new `BeerId|NewName` rows and `Delete` the old ones. Each score takes 2 actions, so ≤ 50 beers fit in one atomic batch; larger events are chunked.
2. **Taster row**: one transaction in the `tasters` partition that `Add`s the new RowKey with the same token, email and birth year and `Delete`s the old one. Adding fails if the name was taken meanwhile.
3. **Token row**: upsert with the new `TasterName`.

The plan (which rows to add and delete) is built by a pure function `Scores.renamePlan oldName newName scores` so it can be unit-tested. A detail-only edit (same name) is a single `UpsertEntity(Replace)` that keeps the token.
- *Alternative:* introduce a taster GUID as RowKey and reference it from scores. It is cleaner, but the Console, results, scores and every existing event would need migration or dual handling. The user chose to keep name keys.

### 4. Single-taster add and remove in Common
`Tasters.addTaster` creates a token with `TasterTokens.newToken` and inserts the taster row with `AddEntity`. A 409 means the name was taken concurrently; this maps to the "name taken" error. It then upserts the token row. `Tasters.removeTaster` deletes the taster row and its token row; it is only called in `Setup`, where no score rows exist (`ensureMatrix` runs when scoring opens). State checks stay in the handlers, plus a pure helper `TasterEdits.canEdit state` / `canAddOrRemove state` next to `ScoreWrites` in `ScoringState.fs`, so they are unit-tested.

### 5. Confirmation email sent inline before the redirect
One SMTP send (about 1–2 s) is acceptable on a signup. Sending inline lets the scoring page say truthfully whether the email went out. Failures are logged and give `registered=failed`. If email is not configured, the result is also `failed`, with the same "bookmark this page" notice. Subject and body are new `Translations` entries (`SignupEmailSubject`, `SignupEmailBody name event link`), which reuse the plain-text + HTML alternative from `Email.sendEmail`.
- *Alternative:* a background send. Rejected because the page could no longer report the outcome.

### 6. Duplicate email resends the existing link and shows a neutral page
If the email matches an existing taster, the existing link is emailed and a "check your email" page (status 200) is rendered. The link and the name are never shown, so typing someone else's address only sends them their own link. It does reveal that the address is registered for this event, which is accepted (low value, `Setup` only).

### 7. Admin UI in the existing taster section
- **Signup section** (in `Setup` only) above `#taster-links`: QR SVG for `{baseUrl}/{guid}/join` (via `QrCode.svg`), a copyable link, and a link to `GET /{guid}/admin/signup-qr`. That page goes through `requireAdmin` and renders a full-screen QR code with the event name and URL for a projector.
- **Edit**: each taster row gets a `<details><summary>Edit</summary>` form (no JS needed) that posts to `POST /{guid}/admin/taster` with `originalName`, `name`, `email`, `birthYear`. Results come back as `?notice=` codes (`tasterupdated`, `nametaken`, `invalidname`, `invalidemail`, `invalidyear`, `tasterlocked`).
- **Remove** (in `Setup` only): `POST /{guid}/admin/remove-taster` with `taster`. Without `confirm=yes` it re-renders the dashboard with a confirmation box, as finish/send-links do. `renderAdmin`'s growing list of optional confirmation parameters is folded into a small `AdminConfirm` DU (`FinishMissing | SendLinks | SendResults | RemoveTaster`) to keep the call sites readable.
- Every write calls `dc.Invalidate guid`.

## Risks / Trade-offs

- [The Console Tasters push in `Setup` deletes web signups] → The user chose to keep the Console as it is. Documented in `CLAUDE.md`; admins should not push tasters once signup is in use.
- [A rename is not atomic across three tables; a crash midway leaves scores or token under one name and the taster row under the other] → Each step is atomic on its own, scores are moved first, and the admin gets an error notice. Retrying the same rename moves any score rows still under the old name. The `Tasters` function looks up leftover old-name scores even when the taster row already has the new name.
- [A score posted by the taster during a rename can land under the old name] → It is rare (the admin edits seconds-long); the retry behaviour above also picks up stragglers.
- [Anyone who knows the event GUID can register junk while the event is in `Setup`] → Admin removal; the window is short; rate limiting is a possible follow-up.
- [Case-insensitive uniqueness is checked in code while RowKeys are case-sensitive; two simultaneous signups "Ola" and "ola" could both succeed] → Very unlikely; the admin can rename or remove one.
- [Inline SMTP makes the signup POST slower] → Acceptable for a single message; the page reports the outcome.

## Migration Plan

No schema or data migration. Deploy as usual via CI. Old events keep working because signup is offered only in `Setup` and renames work on name-keyed data. To roll back, redeploy the previous build; tasters created by signup are ordinary taster rows with tokens.
