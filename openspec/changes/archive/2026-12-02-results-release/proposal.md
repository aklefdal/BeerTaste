# Proposal

## Why

With `web-scoring`, tasters score on their phones, but the results and the score table are still public to anyone with the event GUID, so tasters could spoil the reveal before the admin presents it. Sending the results email still requires running the Console, and it only reaches the admin's own addresses (`Email.isAdmin`). The admin dashboard can only be reached by typing its URL. The admin needs to control when results become visible, send them to the participants from the web as the last step of the tasting, and get to the dashboard from the event pages.

## What Changes

- The event lifecycle gets a final state, `Presented`, after `Closed`: `Setup` -> `Scoring` -> `Closed` -> `Presented`. Only the admin can mark an event as presented, and only from `Closed`. The admin can take it back to `Closed` (for example after pressing the button by mistake). Nobody can change scores in `Presented`.
- Results pages (`/{guid}/results` and every `/{guid}/results/*` page) and the score table (`/{guid}/scores`) are only shown to non-admins when the event is `Presented`. Before that they get a "results not yet available" page. Admins can always see them, so they can prepare and present.
- When the viewer is an admin, every event page (`/{guid}` and its beers, tasters, scores and results pages) shows a navigation link to the event's admin dashboard `/{guid}/admin`. Other viewers do not see the link.
- The admin dashboard gets "Mark as presented" in `Closed` and "Back to closed" in `Presented`, next to the existing lifecycle buttons.
- The dashboard gets "Send results email", only in `Presented`. It sends one email per taster with an email address, with a link to the results page. A confirmation step states the number of recipients and, if the results were sent before, when and to how many. The event records when the email was sent and to how many.
- A "Send test email to me" action sends the results email only to the logged-in admin. This replaces the hardcoded recipient allowlist (`Email.isAdmin`).
- The taster's scoring page in `Presented` shows their own scores read-only, as in `Closed`, plus a link to the results.
- Emailing taster links (from `web-scoring`) stays limited to `Setup` and `Scoring`, so it is not offered in `Presented`.
- **BREAKING (Console workflow):** the Console no longer reads scores, opens the results page or sends results emails. After pushing beers and tasters in `Setup` it is finished. Its SMTP configuration is removed. `BeerTaste:ResultsBaseUrl` stays, only to print the dashboard link.

Out of scope: per-taster personal result pages, reminder emails, scheduled sending, and hiding the beers and tasters pages (they stay public, as today).

## Capabilities

### New Capabilities
- `results-visibility`: who can see results pages and the score table, depending on the event's state and whether the viewer is an admin.
- `results-email`: sending the results email to the event's tasters from the web, including the test send, the confirmation step and recording what was sent.

### Modified Capabilities
- `tasting-lifecycle`: adds the `Presented` state and the transitions `Closed` -> `Presented` and `Presented` -> `Closed`. Score writes are rejected for everyone in `Presented`. Legacy events without a stored state are treated as `Presented` instead of `Closed`.
- `taster-scoring`: the scoring page in `Presented` (read-only scores and a link to the results).
- `scoring-admin`: lifecycle controls for `Presented`, the admin link on event pages, and taster-link emails not offered in `Presented`.

All three are introduced by `web-scoring`, so `web-scoring` must be archived before this change's delta specs can be validated.

## Impact

- **BeerTaste.Common**: `ScoringState` gets `Presented`, `StateCommand` gets `Present` and `Unpresent`, and `transition`, `ScoreWrites.canWrite` and the legacy default are updated. The event entity gets `ResultsSentAt` and `ResultsSentCount`. In `Email.fs`, `isAdmin` is removed and a pure, tested results-recipient function is added next to `scoringLinkRecipients`. Sending reuses `sendEmails` (plain text plus HTML).
- **BeerTaste.Web**: a visibility check on all results routes and `/{guid}/scores`, plus a "not yet available" page. `Layout.fs` gets an admin flag that shows the admin link, computed by the handlers with `Users.isAdmin`. `present` and `unpresent` commands on `POST /{guid}/admin/state`, and new actions `POST /{guid}/admin/send-results` and `/send-test`. Results links are built from the request's host, like taster links. `ScoringView` handles `Presented`, and `AdminView.canSendLinks` is limited to `Setup` and `Scoring`. EN + NO translations. The cache is already invalidated on state changes.
- **BeerTaste.Console**: removes `fetchScoresFromAzure`, `showResults`, `sendEmailsToTasters` and the SMTP configuration. In Common, `Email.isAdmin` and `Email.createBeerTasteResultsEmail` are removed.
- **Configuration / deployment**: none new. SMTP is already configured in the Azure Web App for taster-link emails.
- **Data**: legacy events (no stored state, treated as `Closed` by `web-scoring`) would hide their existing public results. To keep them visible, they are treated as `Presented`. This adjusts the legacy default defined in `web-scoring`.
- **Depends on**: `web-scoring` (lifecycle, admin gate, admin dashboard, SMTP in the Web, taster-link emails).
