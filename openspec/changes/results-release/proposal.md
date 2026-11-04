# Proposal

## Why

Once `web-scoring` is in place, tasters score on their phones, but the results and the score table are still public to anyone with the event GUID. Tasters could therefore spoil the reveal before the admin presents it. Sending the results email also still requires running the Console. The admin needs to control when results become visible and to send them to participants from the web, as the last step of the tasting.

## What Changes

- The event lifecycle gets a final state, `Presented`, after `Closed`: `Setup` -> `Scoring` -> `Closed` -> `Presented`. Only the admin can mark an event as presented, and only from `Closed`. The admin can take it back to `Closed` (for example after pressing the button by mistake).
- Results pages (`/{guid}/results` and every `/{guid}/results/*` page) and the score table (`/{guid}/scores`) are only shown to non-admins when the event is `Presented`. Before that they get a "results not yet available" page. Admins can always see them, so they can prepare and present.
- The admin dashboard gets "Mark as presented" and "Send results email" actions. Sending is only allowed in `Presented`. It sends one email per taster with an email address, records when it was sent and to how many, and asks for an explicit confirmation before sending again.
- **BREAKING (Console workflow):** the Console no longer opens the results page or sends results emails. After pushing beers and tasters in `Setup` it is finished.
- The hardcoded recipient allowlist (`Email.isAdmin`), which today limits results emails to the admin's own addresses, is replaced with sending to the event's tasters. A "send test email to me" action sends the email only to the logged-in admin first.
- SMTP configuration (`BeerTaste:Smtp:*`) and `BeerTaste:ResultsBaseUrl` move from the Console to the Web configuration.

Out of scope: per-taster personal result pages, reminder emails, scheduled sending, and hiding the beers and tasters pages (they stay public, as today).

## Capabilities

### New Capabilities
- `results-visibility`: who can see results pages and the score table, depending on the event's state and whether the viewer is an admin.
- `results-email`: sending the results email to the event's tasters from the web, including the test send, recording what was sent, and protection against double sending.

### Modified Capabilities
- `tasting-lifecycle`: adds the `Presented` state and the transitions `Closed` -> `Presented` and `Presented` -> `Closed`. Score writes are rejected for everyone in `Presented`. (This capability is introduced by `web-scoring`, so `web-scoring` must be archived before this change's delta spec can be validated.)

## Impact

- **BeerTaste.Common**: `ScoringState` gets `Presented`, and the transition and write rules are updated. The event entity gets `ResultsSentAt` and `ResultsSentCount`. In `Email.fs`, `isAdmin` is removed and recipient selection becomes a pure, tested function.
- **BeerTaste.Web**: a visibility check on all results routes and `/{guid}/scores`, plus a "not yet available" page. Dashboard actions `POST /{guid}/admin/present`, `/unpresent`, `/send-results`, `/send-test`. SMTP and results-base-URL configuration. EN + NO translations. Cache invalidation on state changes.
- **BeerTaste.Console**: removes `showResults` (opening the browser, sending email) and the SMTP/ResultsBaseUrl configuration.
- **Configuration / deployment**: SMTP secrets must be added to the Azure Web App settings.
- **Data**: legacy events (no stored state, treated as `Closed` by `web-scoring`) would hide their existing public results. To keep them visible, legacy events must instead be treated as `Presented`. This adjusts the legacy default defined in `web-scoring`.
- **Depends on**: `web-scoring` (lifecycle, admin gate, admin dashboard).
