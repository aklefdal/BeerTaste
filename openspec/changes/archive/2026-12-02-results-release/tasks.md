# Tasks

## 1. Lifecycle and rules in Common

- [x] 1.1 Add `Presented` to `ScoringState` and `Present`/`Unpresent` to `StateCommand`, extend `toString`, `tryParse` and `transition` (`Closed -> Presented`, `Presented -> Closed`), and verify with new `ScoringStateTests` for every allowed and rejected transition, including `Scoring -> Presented` and `Presented -> Scoring`
- [x] 1.2 Verify with `ScoringStateTests` that `ScoreWrites.canWrite` rejects both actors in `Presented` (no code change expected)
- [x] 1.3 Change the legacy default in `entityToBeerTaste` from `Closed` to `Presented`, update the doc comment, and verify with entity tests for a missing property, `"Presented"` and the existing states
- [x] 1.4 Add the pure `ResultsVisibility.canSee isAdmin state` and verify with tests for admin and non-admin in all four states
- [x] 1.5 Add `ResultsSent: (DateTimeOffset * int) option` to `BeerTaste`, read `ResultsSentAt`/`ResultsSentCount` in `entityToBeerTaste`, and add the merge update `BeerTasteStorage.recordResultsSent`. Verify with entity tests (with and without the properties) and `dotnet build`
- [x] 1.6 Add the pure `Email.resultsRecipients` and verify with tests (taster without email, blank email, trimmed email, order kept)
- [x] 1.7 Update the CLAUDE.md Common section (`ScoringState`, legacy default, `ResultsVisibility`, results fields on the event) and verify it matches the code

## 2. Console stops after tasters

- [x] 2.1 End the `Program.fs` workflow after `verifyTasters` and remove `fetchScoresFromAzure`, `showResults`, `sendEmailsToTasters`, `getEmailConfig` and `EmailConfig` from `ConsoleSetup`, keeping `ResultsBaseUrl` for the printed dashboard link. Verify with `dotnet build` and a Console run against Azurite that ends after the tasters step and prints the dashboard URL
- [x] 2.2 Remove `Email.isAdmin` and `Email.createBeerTasteResultsEmail` and their tests, and verify with `dotnet build` and `dotnet test`
- [x] 2.3 Update the CLAUDE.md Console section and Configuration (SMTP no longer used by the Console) and verify they match the new workflow

## 3. Page context and admin link

- [x] 3.1 Add `PageContext` to `Layout.fs`, replace the `firebaseConfig` parameter of `layout` and every template with it, register the Firebase config and admin list as a singleton, and add the `pageContext ctx` helper used by all page handlers. Verify with `dotnet build` and that every page still renders (curl each route against Azurite)
- [x] 3.2 Render an "Admin" link to `/{guid}/admin` in `topNavigation` when `IsAdmin` is true, and verify with curl that an admin session sees it on the event, beers, tasters, scores and results pages and that a non-admin session and no session do not
- [x] 3.3 Update the CLAUDE.md Web section (templates take `PageContext`, not `firebaseConfig`) and verify it matches the code

## 4. Results visibility

- [x] 4.1 Add EN + NO strings and a `ResultsNotAvailable` view, and verify both languages render
- [x] 4.2 Add `requireResultsVisible` (via `DataCache.FetchBeerTaste` and `ResultsVisibility.canSee`, 403 page, `Cache-Control: no-store` on both outcomes) and wrap the results hub, the seven results routes and `/{guid}/scores`. Verify with curl for admin, non-admin and no session in `Setup`, `Scoring`, `Closed` and `Presented`, that the 403 response contains no score data, and that `/{guid}`, `/beers` and `/tasters` stay public
- [x] 4.3 Verify that a legacy event without a stored state shows its results to a viewer who is not logged in (Azurite entity without `ScoringState`)

## 5. Dashboard lifecycle for Presented

- [x] 5.1 Accept `present` and `unpresent` on `POST /{guid}/admin/state`, show "Reopen scoring" and "Mark as presented" in `Closed` and "Back to closed" in `Presented` (EN + NO), and verify both transitions, a rejected `present` from `Scoring`, and that results become visible and hidden again for a non-admin
- [x] 5.2 Render the score matrix read-only in `Presented` and make the locked notice say that the event must be taken back to `Closed` first. Verify that an admin score POST in `Presented` changes nothing and shows the notice
- [x] 5.3 Change `AdminView.canSendLinks` to `Setup | Scoring` and verify that the taster-link buttons are hidden and a send-links POST is refused in `Presented`

## 6. Scoring page in Presented

- [x] 6.1 Show the `Closed` content plus a link to the results in `ScoringView` for `Presented` (EN + NO), use the "scoring is finished" message for taster POSTs in `Presented`, and verify the page, a rejected JSON and form POST, and that the page still has no external URLs or scripts

## 7. Results email

- [x] 7.1 Add EN + NO strings for the results email (subject, plain-text body with the results link) and the dashboard texts (buttons, confirmation, previous send, notices, not presented, no verified email)
- [x] 7.2 Add `POST /{guid}/admin/send-results` (admin, anti-forgery, SMTP configured, `Presented` only, confirmation step with recipient count, tasters without email and previous send, `sendEmails`, `recordResultsSent` when at least one was sent, cache invalidation, `resultssent` notice with failed names) and the dashboard section that shows the last send. Verify against Azurite and a local SMTP sink: confirmation, send, second send showing the earlier one, a taster without email, refused in `Closed`, SMTP down, and that each email links to `/{guid}/results` with an HTML link
- [x] 7.3 Add `POST /{guid}/admin/send-test` (admin, anti-forgery, SMTP configured, `Closed` or `Presented`, only to the admin's verified email, not recorded) and verify that one email reaches the admin address and the record is unchanged
- [x] 7.4 Show the "email is not configured" message for the results email when SMTP is missing, and verify by running without `BeerTaste:Smtp:*`
- [x] 7.5 Document the new routes and the results email in `BeerTaste.Web/README.md` and CLAUDE.md (routes list, `Email.fs` note) and verify they match the code

## 8. Integration

- [x] 8.1 Run `.\Format.ps1`, `.\Check-Format.ps1`, `dotnet build -c Release` and `dotnet test`, and verify all pass
- [x] 8.2 End-to-end run against Azurite: Console setup -> open scoring -> score -> finish -> results hidden for a taster -> mark as presented -> results visible, admin link shown only to the admin -> send test email -> send results email -> back to closed hides results again

## Workflow follow-up

- Archive `web-scoring` before validating or archiving this change, so `tasting-lifecycle`, `taster-scoring` and `scoring-admin` have main specs.
- After deploying, send a results email to yourself and check that the link is clickable in Outlook.
- Archive this change after it has been reviewed and deployed.
