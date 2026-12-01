# Design

## Context

See `proposal.md` for motivation and the specs under `specs/` for required behavior. The constraints that shape the design:

- Tasters are keyed by name (`tasters`: PK = event GUID, RK = taster name) and scores reference the taster by name (`scores`: RK = `"{BeerId}|{TasterName}"`). There is no stable taster ID.
- The Console replaces beers, tasters and scores with delete-then-insert. Today the `ScoreSchema` step also writes an empty score row for every beer x taster pair.
- `Results.fs` builds per-taster and per-beer arrays from the score list and converts a missing value to 0. The correlation functions assume every taster has a row for every beer, so the score matrix must stay complete.
- The event GUID is already public (results URLs, results email), so it cannot act as a secret.
- Server-side Firebase sessions exist (`Sessions.fs`, `AuthMiddleware.fs`). The session and `User` carry name and account id, but not email. `FirebaseAuth.verifyIdToken` already returns `Email` and `EmailVerified`.
- `DataCache` caches beers, tasters, scores and event per GUID for 10 minutes, on the assumption that the data is immutable.
- Anti-forgery is wired up (`FormHelpers.antiforgeryInput`, `validateAntiforgery`).

## Goals / Non-Goals

**Goals:**
- Keep pure, testable rules (state transitions, who may write, token merge) in Common. Web and Console only call them.
- No breaking change to existing events or their result pages.
- The scoring page is fast and light on a phone in a basement with poor signal.

**Non-Goals:**
- Running several web instances (cache invalidation stays per process).
- Per-event owners. The admin list is global until events are created from the web.
- Live push updates (the dashboard is refreshed manually).

## Decisions

### D1. Scoring state on the event entity
Add `ScoringState: ScoringState` (DU `Setup | Scoring | Closed`) to the `BeerTaste` record, stored as the string property `ScoringState` on the `beertaste` entity. A missing property maps to `Closed`. `addBeerTaste` writes `Setup`. The state is changed with a merge update of that single property.

A pure function in Common, `ScoringState.transition : ScoringState -> StateCommand -> Result<ScoringState, TransitionError>`, encodes the allowed transitions. The handlers check the preconditions (beers and tasters exist) before calling the store.

*Alternative:* a separate state table. Rejected because the state belongs to the event and is read together with it.

### D2. Write rules as a pure function
`ScoreWrites.canWrite : Actor -> ScoringState -> bool`, where `Actor = Taster | Admin`. Taster: only `Scoring`. Admin: `Scoring` or `Closed`. Both the taster handler and the admin handler go through it, so the rule is unit-tested once.

### D3. Tokens: random GUID, lookup table plus taster column
- Token = `Guid.NewGuid().ToString("N")` (122 random bits, 32 hex chars, URL-safe).
- New table `tastertokens`: PK = token, RK = `""`, properties `BeerTasteGuid` and `TasterName`. Resolving `/score/{token}` is one point read.
- The `tasters` entity also gets a `Token` property, so the admin dashboard can list links without scanning `tastertokens`.
- `Taster` record gets `Token: string option` (`None` for legacy events).

*Alternative:* the token only on the taster entity. Rejected because a lookup by a non-key property is a full table scan across all events. *Alternative:* a signed token (HMAC of guid + name). Rejected because it can't be revoked when a taster is removed, and it needs key management.

### D4. Preserving tokens when tasters are pushed again
Replace the Console's delete-then-insert of tasters with `Tasters.replaceTasters`. It fetches the existing tasters and merges them by name with the pure `Tasters.assignTokens (existing: Taster list) (incoming: Taster list) (newToken: unit -> string)`, which keeps the existing token for an unchanged name and creates a new one otherwise. It then deletes the removed tasters and their `tastertokens` rows, and upserts the rest along with their token rows. A rename counts as remove + add, which gives a new link. That's acceptable during `Setup`.

### D5. Complete score matrix when scoring opens
On `Setup -> Scoring`, the handler calls `Scores.ensureMatrix beers tasters`, which inserts an empty score row for each missing (beer, taster) pair and never overwrites existing rows. The pure part, `Scores.missingPairs beers tasters scores`, is unit-tested. Single score writes use `Scores.upsertScore` (`UpsertEntity` with `Replace`). Clearing a score stores `ScoreValue = null`, which keeps the matrix complete.

### D6. Admin gate: global allowlist of verified emails
- Config `BeerTaste:AdminEmails` (array, case-insensitive). If it's missing, nobody is admin.
- `POST /auth/session` stores the email on the `Session` **only when `EmailVerified` is true**. `Session` and `User` get `Email: string option`. `authenticateSession` passes it on to the `User` in `HttpContext.Items`.
- `AuthMiddleware.isAdmin : string list -> User -> bool` (pure), plus a handler wrapper `requireAdmin` that returns a login prompt page when the user isn't logged in, and 403 when they're logged in but not an admin.
- Existing sessions have no email. The admin logs in again once after deploy.

*Alternative:* `OwnerEmail` on each event. Postponed until events are created from the web. Then the check becomes `email = event.OwnerEmail`, behind the same `requireAdmin`.

### D7. Routes and request flow

```
GET  /score/{token}[?beer=N]        scoring page (one beer, default = first unscored)
POST /score/{token}                 form: beerId, value  -> 303 to GET ?beer=N&saved=1
                                    (Accept: application/json -> JSON {beerId, value})
GET  /{guid}/admin                  dashboard
POST /{guid}/admin/state            form: command = open|finish|reopen, confirm
POST /{guid}/admin/score            form: tasterName, beerId, value ("" = clear)
```

All POSTs validate anti-forgery. This works for tasters without a login because the anti-forgery cookie doesn't depend on a user. The taster POST resolves the token first and never accepts an event GUID or taster name from the client. Post/Redirect/Get keeps the back button and reloads safe.

### D8. Scoring page uses its own minimal layout
The scoring page doesn't use `Layout.fs`, because that layout loads the Firebase SDK and login widget from external CDNs. It gets a small dedicated layout (`templates/ScoringLayout.fs`): no third-party scripts, a `<meta name="referrer" content="no-referrer">` tag plus a `Referrer-Policy: no-referrer` header, `X-Robots-Tag: noindex`, and `Cache-Control: no-store`. It has its own inline CSS: system font, body 18-20 px, black on white (21:1), 2 x 5 grid of buttons of at least 64 px, selected = inverted + check mark, `aria-pressed`, and `aria-label` such as "Score 6 for beer 4". It works without JS, and a small inline script enhances it with `fetch` + live region "Saved". There's no auto-advance after a tap. The prominent "Next" button keeps the taster in control and avoids losing their place after a mis-tap.

### D9. Admin dashboard
`templates/AdminView.fs` uses the normal `Layout.fs`. The matrix is a table where each cell is a small form with a `<select>` (empty, 1-10) and a save button. An inline script auto-submits on change. Lifecycle buttons are forms. "Finish" with missing scores shows a confirm step (a server-rendered confirmation, not only a JS `confirm()`). QR codes are rendered server-side as inline SVG with **QRCoder** (new NuGet in Web only), so no extra client library is needed and the token is never sent to a third party. "Open as {taster}" is a plain link to `/score/{token}`.

### D10. Cache handling
`DataCache` gets `Invalidate(beerTasteGuid)`, which removes all four keys. It's called after every web write (score, state). The scoring page and the admin dashboard read scores and state directly from storage, bypassing the cache (small partitions, one query each). Beers and tasters may be read through the cache. Console writes in `Setup` don't reach the web cache: the dashboard reads directly, and result pages for a `Setup` event have nothing to show. This is an accepted trade-off.

### D11. Console changes
- `verifyTasters`: no `createScoreSchema`. Uses `Tasters.replaceTasters` (D4).
- `verifyBeers` and `verifyTasters`: fetch the event first. If the state isn't `Setup`, print that the event is locked and skip the push while still reading the data for later steps.
- `verifyScores` is replaced by fetching scores from Azure (`Scores.fetchScores`). `showResults` and sending email stay unchanged until `results-release`.
- `Scores.fs` in the Console (ScoreSchema read/write, `ScoresSchemaState`) is removed. The `TastersSchema` printable sheet stays.

## Risks / Trade-offs

- [Taster arrives after scoring has opened] -> They can't be added, because tasters are frozen outside `Setup`. Mitigation: open scoring only when everyone is present.
- [Scaled out to more than one App Service instance] -> In-memory invalidation only reaches one instance. Mitigation: the scoring page and dashboard bypass the cache. Results could be stale up to 10 minutes on another instance. Document the single-instance assumption.
- [Taster link forwarded or shoulder-surfed] -> Someone else can change that taster's scores. Accepted (low stakes). The admin sees and can correct every score. A removed taster's link stops working.
- [Two tabs or devices with the same token] -> Last write wins per beer. Acceptable, because each write is a single value.
- [Admin's session predates the email field] -> They aren't admin until they log in again. Mitigation: the dashboard's 403 page says "log out and in again".
- [Legacy events default to `Closed`] -> The admin can still edit their scores via the dashboard, which is harmless and occasionally useful.
- [Antiforgery cookie blocked on a taster's phone] -> POST fails. Mitigation: show a friendly error page with a retry link instead of a bare 400.

## Migration Plan

1. Deploy Common + Web. New tables are created on startup. Existing events read as `Closed`, and results are unchanged.
2. Add `BeerTaste:AdminEmails` to user secrets and to the Azure app settings (`BeerTaste__AdminEmails__0`).
3. Release the updated Console at the same time. An old Console run against a new event would still delete tokens and write scores, so stop using the old build.
4. Rollback: redeploy the previous Web build. Extra entity properties and the `tastertokens` table are ignored by old code.

## Open Questions

- Should the scoring page show beer details beyond number and name (producer, ABV, type)? This is purely presentational and can be decided during implementation.
