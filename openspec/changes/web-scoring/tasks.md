# Tasks

## 1. Scoring state in Common

- [x] 1.1 Add `ScoringState` DU (`Setup | Scoring | Closed`), `StateCommand` and the pure `transition` function, and verify with new xUnit tests covering every allowed and rejected transition
- [x] 1.2 Add `ScoringState` to the `BeerTaste` record and entity conversion (missing property -> `Closed`, `addBeerTaste` writes `Setup`), plus `setScoringState` as a merge update, and verify with tests for entity round-trip and legacy mapping
- [x] 1.3 Add `Actor` and the pure `canWrite` rule (taster: `Scoring` only; admin: `Scoring` or `Closed`) and verify with tests for all actor x state combinations

## 2. Tokens and tasters in Common

- [x] 2.1 Add the `tastertokens` table to `BeerTasteTableStorage` (update the doc comment and CLAUDE.md table list) and verify `dotnet build` succeeds
- [x] 2.2 Add `Token: string option` to `Taster` and its entity conversion, and verify with a round-trip test, including a legacy entity without a token
- [x] 2.3 Implement pure `Tasters.assignTokens existing incoming newToken` and verify with tests: unchanged name keeps token, new name gets new token, removed name is dropped, legacy taster without token gets one
- [x] 2.4 Implement `Tasters.replaceTasters` (merge, delete removed tasters and their token rows, upsert tasters and token rows) and `TasterTokens.resolve token -> (beerTasteGuid, tasterName) option`, and verify with `dotnet build` plus a manual run against Azurite or the dev storage

## 3. Scores in Common

- [x] 3.1 Implement pure `Scores.missingPairs beers tasters scores` and verify with tests (empty, partial and complete matrix)
- [x] 3.2 Implement `Scores.ensureMatrix` (insert only missing empty rows) and `Scores.upsertScore` (single score, `None` = clear) with value validation 1-10, and verify with tests for validation and `dotnet build`

## 4. Admin identity

- [x] 4.1 Add `Email: string option` to `Session` and `User`. Store the email in `POST /auth/session` only when `EmailVerified`, and pass it through `authenticateSession`. Verify with updated `SessionsTests` (entity round-trip with and without email)
- [x] 4.2 Add pure `isAdmin adminEmails user` (case-insensitive, `None` email -> false), read `BeerTaste:AdminEmails` in `Program.fs`, and add a `requireAdmin` handler wrapper (not logged in -> login prompt page, not admin -> 403 page). Verify with unit tests for `isAdmin` and manually: logged out, non-admin and admin all see the right response on `/{guid}/admin`
- [x] 4.3 Document `BeerTaste:AdminEmails` in `BeerTaste.Web/README.md` and CLAUDE.md Configuration, and verify the documented `dotnet user-secrets set` command works

## 5. Cache

- [x] 5.1 Add `DataCache.Invalidate beerTasteGuid` (removes the beers, tasters, scores and beertaste keys) and update the class comment about immutability. Verify manually that a result page reflects a score change made in the dashboard straight away

## 6. Taster scoring page

- [x] 6.1 Add EN + NO strings for the scoring page to `Translations` and verify both languages render
- [x] 6.2 Create `templates/ScoringLayout.fs` (no third-party scripts, `no-referrer` meta, inline high-contrast CSS, zoom allowed) and verify that the page source has no external script or style URLs
- [x] 6.3 Create `templates/ScoringView.fs` covering all three states: one beer per screen, 2 x 5 buttons with `aria-pressed` and `aria-label`, saved confirmation, position indicator, prev/next, overview with jump links, read-only list in `Closed` and a not-started message in `Setup`. Verify by rendering each state in the browser
- [x] 6.4 Add `GET /score/{token}` (resolve token, 404 "link not valid" page, default to the first unscored beer, headers `Referrer-Policy`, `X-Robots-Tag`, `Cache-Control: no-store`) and verify valid, invalid and malformed tokens in the browser and with `curl -I`
- [x] 6.5 Add `POST /score/{token}` (anti-forgery, resolve token, `canWrite Taster`, validate beer and value, `upsertScore`, invalidate cache, 303 redirect, or JSON when `Accept: application/json`, friendly error page on failure). Verify by scoring with JS disabled and enabled, and by checking a rejected POST in `Closed`
- [ ] 6.6 Add the small inline progressive-enhancement script (fetch + live region "Saved") and verify scoring without page reloads, with the screen reader announcement in a mobile emulator
- [x] 6.7 Check accessibility: at 320 px width no horizontal scroll and targets at least 56 px, greyscale check of the selected state, 200% zoom, keyboard-only use and a Lighthouse accessibility audit with no errors

## 7. Admin dashboard

- [x] 7.1 Add the QRCoder NuGet to BeerTaste.Web (`dotnet add package`) and a helper that renders a URL as inline SVG, and verify that a QR code scanned with a phone opens the expected URL
- [x] 7.2 Add EN + NO strings for the dashboard and verify both languages render
- [x] 7.3 Create `templates/AdminView.fs`: state and lifecycle buttons, the beer x taster matrix with per-cell edit forms, per-taster progress, link + copy button + QR + "Open as" per taster, and a confirm step for finishing with missing scores. Verify by rendering an event in each state
- [x] 7.4 Add `GET /{guid}/admin` behind `requireAdmin` (reads state, tasters and scores directly from storage) and verify that it lists current data after a Console push
- [x] 7.5 Add `POST /{guid}/admin/state` (anti-forgery, `transition`, require beers and tasters for open, `ensureMatrix` on open, confirmation when missing scores on finish, invalidate cache) and verify open, finish with and without missing scores, and reopen in the browser
- [x] 7.6 Add `POST /{guid}/admin/score` (anti-forgery, `canWrite Admin`, set or clear, invalidate cache) and verify that a correction shows on the dashboard, on the taster's page and in the results

## 8. Console

- [x] 8.1 Remove ScoreSchema creation and reading (`BeerTaste.Console/Scores.fs`, `createScoreSchema`, `verifyScores` push) and fetch scores from Azure for the results/email step. Verify that `dotnet build` succeeds and a Console run leaves web scores untouched
- [x] 8.2 Use `Tasters.replaceTasters` in `verifyTasters` and verify that re-pushing tasters in `Setup` keeps existing tokens (dashboard links unchanged)
- [x] 8.3 Block beers and tasters pushes when the event isn't in `Setup`, with a clear message, and verify by running the Console against an event in `Scoring`
- [x] 8.4 Update the CLAUDE.md Console section and the Excel sheet description (no ScoreSchema) and verify they match the new workflow

## 9. Integration

- [x] 9.1 Run `.\Format.ps1`, `.\Check-Format.ps1`, `dotnet build -c Release` and `dotnet test`, and verify all pass
- [ ] 9.2 End-to-end dry run with 3 beers and 3 tasters: Console setup -> open scoring -> score from two phones (one via QR) -> admin corrects a score -> finish -> results pages show the expected values -> Console results step reads the web scores

## 10. Emailing taster links

- [x] 10.1 Add pure `Email.configFromSettings` and `Email.scoringLinkRecipients` to Common, and verify with unit tests (missing/invalid settings, tasters without email or token)
- [x] 10.2 Read `BeerTaste:Smtp:*` in the Web, add `POST /{guid}/admin/send-links` (admin, anti-forgery, `Setup`/`Scoring` only, confirm step for all tasters, one taster without confirm, result notice with failed names) and EN + NO strings for the dashboard and the email. Verify against Azurite and a local SMTP sink: confirm step, all and single sends, taster without email, `Closed` refused and buttons hidden, SMTP down reported
- [x] 10.3 Document `BeerTaste:Smtp:*` for the Web in `BeerTaste.Web/README.md` and CLAUDE.md

## Workflow follow-up

- Start the follow-up change `results-release` (Presented state, hidden results until presented, results email from the web).
- Archive this change after it has been reviewed and deployed.
