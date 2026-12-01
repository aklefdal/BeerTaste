# Proposal

## Why

Scores are collected today on paper or by the admin in the Excel `ScoreSchema` sheet and then pushed to Azure by the Console, which makes the admin a bottleneck during the tasting. Letting every taster enter their own scores on their phone is the first real interactive step towards the web-only tasting platform in `PLAN.md`, and the web-side auth needed to protect admin actions is already in place.

## What Changes

- Each taster gets a secret, unguessable scoring token. The personal link `/score/{token}` identifies both the taster and the event, so tasters never log in.
- New mobile-first scoring page for tasters: one beer per screen, big 1-10 buttons, each tap saved at once with a visible confirmation, an overview of scored and unscored beers, and accessibility for users with impaired dexterity and vision. Works without JavaScript.
- The event gets a scoring state: `Setup` -> `Scoring` -> `Closed`. The admin can reopen `Closed` back to `Scoring`. Tasters can only change their scores while the event is in `Scoring`. After `Closed` they can still see their own scores but not change them.
- New admin dashboard `/{beerTasteGuid}/admin`: open/finish/reopen scoring, a beer x taster score matrix where any score can be edited, per-taster completion, and per-taster link + QR code plus "open as taster".
- The admin gate is a Firebase login whose verified email is in the configured `BeerTaste:AdminEmails` list. The event GUID and short name are **not** treated as secrets.
- **BREAKING (Console workflow):** the web owns scores. The Console no longer creates the `ScoreSchema` sheet, no longer reads it, and no longer writes scores. It also refuses to push the Beers or Tasters sheets once scoring has opened. When it pushes Tasters during `Setup`, existing tokens are kept for tasters who are still present.
- Cached event data (`DataCache`) is invalidated when scores or scoring state change, so pages are not served stale data while an event is in progress.

Out of scope (follow-up change `results-release`): hiding results pages until the admin has presented them, the `Presented` state, and sending the results email from the web instead of the Console. Blind tasting, live/real-time updates, beer-by-beer pacing controlled by the admin, and creating events or beers/tasters from the web are also out of scope.

## Capabilities

### New Capabilities
- `tasting-lifecycle`: the scoring state of an event (`Setup`, `Scoring`, `Closed`), the allowed transitions, and how the state controls who may write scores and when the Console may push data.
- `taster-scoring`: per-taster secret tokens and the token-based mobile scoring page, including its accessibility and mobile requirements.
- `scoring-admin`: admin authorization and the admin dashboard: lifecycle controls, score matrix editing, completion overview, and taster link distribution.

### Modified Capabilities
<!-- No existing specs in openspec/specs/. -->

## Impact

- **BeerTaste.Common**: `BeerTaste` record and entity get a scoring state. `Taster` gets a scoring token, and a token lookup is added (new `tastertokens` table in `Storage.fs`). `Scores` gets an individual upsert. `User`/`Session` carry the verified email.
- **BeerTaste.Web**: new routes (`/score/{token}` GET/POST, `/{guid}/admin` and its POST actions), new templates for the scoring page and admin dashboard, QR code generation (new NuGet dependency), admin authorization helper, `DataCache` invalidation, Translations (EN + NO) for all new UI text, configuration `BeerTaste:AdminEmails`.
- **BeerTaste.Console**: score sheet creation/reading and score push removed. Beers/Tasters push is blocked outside `Setup` and keeps existing tokens. The results-email step stays for now, reading scores from Azure.
- **Data**: existing events have no scoring state and are treated as `Closed`, so their results and scores are unchanged.
- **Tests**: new unit tests in `BeerTaste.Tests` for lifecycle transitions, write authorization rules, token generation, and preserving tokens when tasters are pushed.
