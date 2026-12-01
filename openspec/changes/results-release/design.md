# Design

## Context

See `proposal.md` for motivation and the specs under `specs/` for required behavior. The current code (after `web-scoring`) that shapes the approach:

- `ScoringState` (`Setup | Scoring | Closed`), `StateCommand` (`Open | Finish | Reopen`), the pure `ScoringState.transition` and `ScoreWrites.canWrite` live in Common. `entityToBeerTaste` maps a missing `ScoringState` property to `Closed`. The Console treats every state except `Setup` as locked.
- The dashboard changes state through `POST /{guid}/admin/state` with a `command` form field, and every state change calls `DataCache.Invalidate`.
- Results pages and `/{guid}/scores` read through `DataCache` (10-minute TTL per event) and render with `Layout.fs`. Every template takes `firebaseConfig: FirebaseConfig option` and passes it to `layout`, which renders the top navigation. The layout knows nothing about the current user.
- The admin check is `Users.isAdmin adminEmails user`, where `user` comes from `getCurrentUser ctx`. `adminEmails` is passed as a parameter to the admin handlers.
- Emailing taster links already works from the web: SMTP settings are read into the `WebEmail` singleton, `Email.sendEmails` sends plain text plus an HTML alternative, the dashboard has a server-rendered confirmation step, and results are reported with `?notice=` codes after a redirect.
- The Console's last steps (`fetchScoresFromAzure`, `showResults`, `sendEmailsToTasters`) read scores, open the results page and email only addresses on the hardcoded `Email.isAdmin` list. `BeerTaste:ResultsBaseUrl` is also used to print the dashboard URL after tasters are pushed.

## Goals / Non-Goals

**Goals:**
- Keep the state and visibility rules pure and unit-tested in Common, like `transition` and `canWrite`.
- Reuse the taster-link email flow (confirmation step, notices, `sendEmails`) for the results email.
- One place decides whether the viewer is an admin for page rendering, instead of each handler.

**Non-Goals:**
- Hiding the event page, beers page or tasters page.
- Per-event owners. Admin is still the global `BeerTaste:AdminEmails` list.
- Sending emails in the background or retrying failed emails automatically.

## Decisions

### D1. `Presented` as a fourth scoring state
`ScoringState` gets `Presented`, `StateCommand` gets `Present` and `Unpresent`, and `transition` adds `Closed, Present -> Presented` and `Presented, Unpresent -> Closed`. `ScoreWrites.canWrite` stays `Taster: Scoring` and `Admin: Scoring | Closed`, so `Presented` rejects every write without new code paths. `entityToBeerTaste` changes its default for a missing property from `Closed` to `Presented`. `toString`/`tryParse` add `"Presented"`.

*Alternative:* a separate `ResultsReleased: bool` on the event. Rejected because it can combine with `Scoring` and give states the lifecycle does not allow, and every rule would have to check two fields.

### D2. Visibility rule in Common, gate in the Web
A pure `ResultsVisibility.canSee (isAdmin: bool) (state: ScoringState) : bool` (true when admin or `Presented`) is unit-tested in Common. In `Program.fs`, a handler wrapper `requireResultsVisible` wraps the results hub, the seven results routes and `/{guid}/scores`. It reads the event through `DataCache.FetchBeerTaste`, which is invalidated on every state change, and either runs the page handler or renders a `ResultsNotAvailable` page with status 403. Both outcomes set `Cache-Control: no-store`, so a browser never shows a stale "not available" page after presenting, or stale results after going back to closed. Unknown events keep today's not-found behavior.

*Alternative:* only hiding the navigation links. Rejected because results URLs are predictable and shared.

### D3. A page context instead of `firebaseConfig` in every template
`Layout.fs` gets a record `PageContext = { Firebase: FirebaseConfig option; IsAdmin: bool }` that replaces the `firebaseConfig` parameter of `layout` and of every template that calls it. `topNavigation` renders an "Admin" link to `/{guid}/admin` when `IsAdmin` is true. Handlers build it with one helper, `pageContext ctx`, which reads the Firebase config and the admin list from a singleton registered at startup (like `WebEmail`) and the user from `getCurrentUser ctx`. `requireResultsVisible` uses the same helper for its admin check.

*Alternative:* an extra `isAdmin: bool` parameter on every template. It touches the same files, but the next per-viewer value would touch them all again. *Alternative:* fetching `/auth/me` from JavaScript and showing the link client-side. Rejected because it flickers, costs a request and the server already knows the user.

### D4. Lifecycle buttons on the existing state endpoint
`POST /{guid}/admin/state` accepts `present` and `unpresent` in addition to `open`, `finish` and `reopen`, all going through `transition`, so invalid transitions are already rejected. `AdminView.lifecycle` shows "Reopen scoring" and "Mark as presented" in `Closed`, and "Back to closed" in `Presented`. The admin score endpoint already rejects `Presented` through `canWrite`. The matrix renders read-only, and the "locked" notice explains that the event must be taken back to `Closed` first.

### D5. Results email reuses the taster-link flow
- `POST /{guid}/admin/send-results`: requires `WebEmail` config and `Presented`. Without `confirm=yes` it renders the dashboard with a confirmation block, showing the recipient count, the tasters without email and the previous send if any. With `confirm=yes` it sends and redirects with a `resultssent` notice that carries the sent count and failed names, like `linkssent`.
- `POST /{guid}/admin/send-test`: requires `WebEmail` config, `Closed` or `Presented`, and a verified email on the current user. It sends one results email to that address, addressed to the admin's name, and redirects with a notice. Nothing is recorded.
- Recipients come from a pure `Email.resultsRecipients (tasters: Taster list) : (Taster * string) list` (tasters with a non-blank email), next to `scoringLinkRecipients`.
- The text comes from new `Translations` entries (subject and body) in the dashboard's language. The results link is `{baseUrl ctx}/{guid}/results`, built from the request like taster links. `sendEmails` adds the HTML alternative, so the link is clickable in Outlook.
- The event entity gets `ResultsSentAt` (ISO 8601 string, like `LastActiveAt` on sessions) and `ResultsSentCount`, written with a merge update `BeerTasteStorage.recordResultsSent` only when at least one email was sent. `BeerTaste` gets `ResultsSent: (DateTimeOffset * int) option`. The cache is invalidated after recording. The dashboard shows the time in Norwegian time (`Europe/Oslo`).

There is no hard block against sending twice. The confirmation step shows the previous send, because sending again is sometimes intended (for example after adding a missing email address).

*Alternative:* a separate results-email page. Rejected because the dashboard already has the confirmation and notice pattern.

### D6. Scoring page in `Presented`
`ScoringView` renders the `Closed` content plus a link to `/{guid}/results` when the state is `Presented`. The scoring page stays on `ScoringLayout` with `no-referrer`, so following the results link does not send the token as referrer. `postScore` uses the "scoring is finished" message for both `Closed` and `Presented`.

### D7. Taster-link emails limited explicitly
`AdminView.canSendLinks` changes from `state <> Closed` to matching `Setup | Scoring`, so a fourth state is not allowed by accident.

### D8. Console stops after pushing beers and tasters
`Program.fs` ends the workflow after `verifyTasters`. `fetchScoresFromAzure`, `showResults` and `sendEmailsToTasters` are removed, and so are `getEmailConfig`, `EmailConfig` on `ConsoleSetup` and the `Spectre`/`System.Diagnostics` code only they use. `BeerTaste:ResultsBaseUrl` stays, only to print the dashboard URL after tasters are pushed. In Common, `Email.isAdmin` and `Email.createBeerTasteResultsEmail` are removed along with their tests, because nothing uses them anymore.

## Risks / Trade-offs

- [Legacy events become `Presented`] → Their dashboards offer "Send results email", so the admin could email participants of an old event by mistake. Mitigation: the confirmation step names the event and the number of recipients.
- [State is cached per instance] → On a scaled-out App Service another instance could show results up to 10 minutes after "Back to closed". Mitigation: the single-instance assumption from `web-scoring` still applies and is documented.
- [Result pages cached by browsers or proxies] → Mitigation: `Cache-Control: no-store` on every gated response (D2).
- [Admin session without verified email] → They are not admin, so they never reach the test send. An admin whose session lost the email logs in again, as described in `web-scoring`.
- [Partial send failure] → The record counts only sent emails, and the notice names the failed tasters. The admin can send again after fixing the problem, and the confirmation shows the earlier send.
- [Old Console build after deploy] → It would still open the results page and email only the hardcoded admin addresses, which is harmless. Stop using it, as with `web-scoring`.

## Migration Plan

1. Archive `web-scoring` first, so the modified capabilities have main specs.
2. Deploy Common + Web. No new configuration: SMTP is already set in Azure for taster links. Events without a stored state read as `Presented`, so their results stay public. Events created by `web-scoring` keep their stored state.
3. Release the updated Console at the same time.
4. Rollback: redeploy the previous Web build. It does not know `"Presented"`, so it maps it to `Closed` (its default for unknown values) and shows results to everyone, as before this change. The extra `ResultsSentAt`/`ResultsSentCount` properties are ignored.
