# scoring-admin Specification

## Purpose

Gives the administrator of a beer tasting a protected web dashboard to run scoring: open and finish it, follow progress, hand out taster links, and correct any taster's scores.
## Requirements
### Requirement: Admin authorization
A user SHALL be an admin of an event only when logged in with a verified email address that is in the configured admin list or equals the event's assigned admin email. The event GUID or short name SHALL NOT grant admin access. Every admin page and admin action SHALL check this on the server, for the event the request is about.

#### Scenario: Configured admin
- **WHEN** a user logged in with a verified email that is in the admin list opens `/{beerTasteGuid}/admin`
- **THEN** the admin dashboard is shown

#### Scenario: Assigned event admin
- **WHEN** a user logged in with a verified email equal to the event's assigned admin email opens `/{beerTasteGuid}/admin`
- **THEN** the admin dashboard is shown

#### Scenario: Not logged in
- **WHEN** a user who is not logged in opens `/{beerTasteGuid}/admin`
- **THEN** the dashboard is not shown and the user is asked to log in

#### Scenario: Logged in but not admin
- **WHEN** a logged-in user whose email is neither in the admin list nor the event's assigned admin email opens `/{beerTasteGuid}/admin` or posts an admin action
- **THEN** the request is refused with status 403 and nothing is changed

#### Scenario: Unverified email
- **WHEN** a user is logged in with an email in the admin list, or equal to the event's admin email, that the identity provider reports as not verified
- **THEN** the user is not treated as admin

### Requirement: Admin actions are protected against forgery
Every admin action that changes data SHALL be a POST that requires a valid anti-forgery token.

#### Scenario: Forged request
- **WHEN** an admin action POST arrives without a valid anti-forgery token
- **THEN** it is rejected and nothing is changed

### Requirement: Lifecycle controls
The dashboard SHALL show the event's lifecycle as an ordered sequence of the four states `Setup`, `Scoring`, `Closed` and `Presented`, each with a short description. States before the event's current state SHALL be marked as done, the current state SHALL be highlighted as the current step, and later states SHALL be marked as upcoming. The status of each step SHALL be available as text, not only as colour or symbols. The dashboard SHALL offer only the transitions allowed from the current state, shown as a forward move to the next state and a back move to the previous state: forward "Open scoring" in `Setup`, "Finish scoring" in `Scoring` and "Mark as presented" in `Closed`; back "Reopen scoring" in `Closed` and "Back to closed" in `Presented`. There SHALL be no back move in `Setup` or `Scoring` and no forward move in `Presented`. The lifecycle SHALL work without JavaScript. Finishing scoring while scores are missing SHALL require an explicit confirmation that states how many scores are missing.

#### Scenario: Lifecycle during scoring
- **WHEN** the admin opens the dashboard of an event in `Scoring`
- **THEN** `Setup` is marked as done, `Scoring` is the current step, and `Closed` and `Presented` are marked as upcoming
- **AND** the only move offered is the forward move "Finish scoring"

#### Scenario: Back and forward from Closed
- **WHEN** the admin opens the dashboard of an event in `Closed`
- **THEN** the dashboard offers the back move "Reopen scoring" and the forward move "Mark as presented"

#### Scenario: Going back moves the current step back
- **WHEN** the admin uses "Back to closed" for an event in `Presented`
- **THEN** the event's state becomes `Closed`
- **AND** the dashboard shows `Closed` as the current step and `Presented` as upcoming

#### Scenario: Finish with missing scores
- **WHEN** the admin taps "Finish scoring" and 5 scores are still missing
- **THEN** the admin is asked to confirm, and told that 5 scores are missing
- **AND** the state only changes after the admin confirms

#### Scenario: Present the results
- **WHEN** the admin taps "Mark as presented" for an event in `Closed`
- **THEN** the event's state becomes `Presented`
- **AND** the dashboard offers "Back to closed"

### Requirement: Score matrix
From the moment scoring opens (`Scoring`, `Closed` and `Presented`), the dashboard SHALL show a matrix of beers by tasters with every current score, clearly marking missing scores. It SHALL show per taster how many beers they have scored out of the total. In `Setup` the dashboard SHALL NOT show the matrix.

#### Scenario: Progress during scoring
- **WHEN** the admin opens the dashboard while Ola has scored 10 of 12 beers
- **THEN** Ola's column shows 10 / 12 and the two missing scores are marked

#### Scenario: No matrix before scoring opens
- **WHEN** the admin opens the dashboard of an event in `Setup`
- **THEN** no score matrix is shown

### Requirement: Admin edits scores
When the event is in `Scoring` or `Closed`, the admin SHALL be able to set, change or clear any taster's score for any beer from the dashboard. Values SHALL be 1 to 10 or empty. The changed score SHALL be visible on the dashboard, to the taster and in the results without waiting for cached data to expire.

#### Scenario: Correcting a mistaken score
- **WHEN** the admin changes Per's score for beer 3 from 1 to 7
- **THEN** the stored score is 7
- **AND** Per's scoring page and the results show 7

#### Scenario: Clearing a score
- **WHEN** the admin clears Kari's score for beer 2
- **THEN** that score is stored as missing

#### Scenario: Invalid value
- **WHEN** the admin submits 11 as a score
- **THEN** nothing is stored and the admin is shown an error

### Requirement: Distributing taster links
For each taster with a scoring link, the Tasters page (`/{beerTasteGuid}/tasters`) SHALL offer admins of the event a copy icon that copies the taster's personal scoring link to the clipboard, and a QR code icon that opens a large QR code of that link. The scoring link itself SHALL NOT be shown as text. The large QR code page SHALL show the taster's name and a QR code large enough to be scanned by a phone from a laptop screen, SHALL be shown only to admins of the event, and SHALL NOT be stored by the browser or shared caches. Taster links and their QR codes SHALL be shown only to admins of the event, in every state of the event. The dashboard SHALL NOT show taster links.

#### Scenario: Taster scans QR code
- **WHEN** Per has lost their link, the admin clicks the QR code icon of Per on the Tasters page and Per scans the QR code on the admin's screen
- **THEN** Per's phone opens Per's own scoring page

#### Scenario: Admin copies a link
- **WHEN** an admin for the event clicks the copy icon of Kari on the Tasters page
- **THEN** Kari's scoring link is on the clipboard, the icon briefly confirms the copy, and the link is not shown on the page

#### Scenario: Visitor sees no links
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/tasters`
- **THEN** the page contains no scoring links, copy icons or QR code icons

#### Scenario: Large QR code for non-admins
- **WHEN** a viewer who is not an admin for the event opens the large QR code page of a taster
- **THEN** it is refused in the same way as other admin pages

#### Scenario: Unknown taster
- **WHEN** an admin for the event opens the large QR code page for a name that is not a taster of the event
- **THEN** a "not found" page is shown

#### Scenario: Taster without a link
- **WHEN** a taster has no scoring token
- **THEN** the Tasters page shows no copy or QR code icon for that taster

### Requirement: Emailing taster links
When email is configured, the admin SHALL be able to email tasters their personal scoring link from the Tasters page: to one taster with an email icon in the taster's row, or, after an explicit confirmation, to all tasters with an email address with a "Send links by email to all tasters" button. This SHALL only be possible in `Setup` or `Scoring`. The email SHALL use the admin's language, and the Tasters page SHALL report emails that could not be sent. The email icon SHALL only be shown for tasters with an email address. When email is not configured, the Tasters page SHALL tell admins that links cannot be emailed.

#### Scenario: Send links to all tasters
- **WHEN** the admin chooses "Send links by email to all tasters" on the Tasters page for an event with 4 tasters, where Per has no email address
- **THEN** the admin is asked on the Tasters page to confirm sending to 3 tasters and told that Per has no email address
- **AND** nothing is sent until the admin confirms
- **AND** after confirming, each of the 3 tasters gets an email with their own scoring link, and the Tasters page reports how many were sent

#### Scenario: Resend to one taster
- **WHEN** the admin clicks the email icon of Kari on the Tasters page
- **THEN** only Kari gets an email with their scoring link, and the Tasters page is shown again at Kari's row with a notice that it was sent

#### Scenario: Taster without email address
- **WHEN** Per has no email address
- **THEN** the row of Per has no email icon

#### Scenario: Sending fails
- **WHEN** the mail server cannot be reached while sending to Kari
- **THEN** the Tasters page says that the email to Kari could not be sent

#### Scenario: Scoring finished
- **WHEN** the event is `Closed`
- **THEN** the Tasters page offers no way to email links, and a send request is refused

#### Scenario: Results presented
- **WHEN** the event is `Presented`
- **THEN** the Tasters page offers no way to email links, and a send request is refused

### Requirement: Signup QR code on the dashboard
While the event is in `Setup`, the dashboard SHALL show the event's signup link as a QR code and as a link that can be copied. It SHALL also offer a large QR code view, for a projector or TV, that is shown only to admins. In other states the dashboard SHALL NOT show the signup section.

#### Scenario: Admin shows the QR code to guests
- **WHEN** the admin opens the dashboard of an event in `Setup` and chooses the large QR code view
- **THEN** a page with a large QR code for `/{beerTasteGuid}/join` and the event's name is shown
- **AND** scanning it opens the signup page

#### Scenario: Scoring has opened
- **WHEN** the admin opens the dashboard of an event in `Scoring`
- **THEN** the dashboard shows no signup QR code or signup link

#### Scenario: Large QR view for non-admins
- **WHEN** a viewer who is not an admin opens the large QR code view
- **THEN** it is refused in the same way as other admin pages

### Requirement: Fresh data for events in progress
Pages showing an event's scores, results or scoring state SHALL reflect any score or state change made through the web within a few seconds, regardless of caching.

#### Scenario: Results after a correction
- **WHEN** the admin corrects a score and then opens a results page for the event
- **THEN** the results include the corrected score

### Requirement: Admin link on event pages
When the viewer is admin for the event, every page of that event (the event page and its beers, tasters, scores and results pages) SHALL show a navigation link to the event's admin dashboard. Viewers who are not admin for that event SHALL NOT see the link.

#### Scenario: Admin browses the results
- **WHEN** an admin for the event opens `/{beerTasteGuid}/results`
- **THEN** the navigation contains a link to `/{beerTasteGuid}/admin`

#### Scenario: Taster browses the beers
- **WHEN** a viewer who is not logged in, or is logged in but not admin for the event, opens `/{beerTasteGuid}/beers`
- **THEN** the page has no link to `/{beerTasteGuid}/admin`

#### Scenario: Event admin on another event's pages
- **WHEN** the assigned admin of one event opens the beers page of another event they are not admin for
- **THEN** the page has no link to that event's admin dashboard

### Requirement: Localized dashboard
All dashboard text SHALL be available in English and Norwegian, chosen in the same way as the rest of the site.

#### Scenario: Norwegian admin
- **WHEN** the admin's language is Norwegian
- **THEN** all dashboard labels, buttons and messages are in Norwegian

### Requirement: Dashboard links to taster editing
The dashboard SHALL NOT contain forms to edit, add or remove tasters, and SHALL NOT contain a taster links section. It SHALL show a link to the event's Tasters page, next to the link for editing beers, whose text says that tasters and their links are found there.

#### Scenario: Admin wants to fix a taster's name
- **WHEN** an admin for the event opens the dashboard
- **THEN** there is a link to `/{beerTasteGuid}/tasters` for tasters and their links, and the dashboard shows no taster links, edit or remove controls

### Requirement: Taster link emails name the sending admin
Every scoring link email sent by an admin action SHALL name the admin who sent it, with their name and verified email address, whether they are the event admin or a global admin. Replies to the email SHALL go to that admin's verified email address. The email SHALL still be sent from the server's configured sender address.

#### Scenario: Event admin sends links
- **WHEN** Kari Nordmann, the event admin with the verified email `kari@example.com`, sends the scoring links to all tasters
- **THEN** each email says that it was sent by Kari Nordmann (kari@example.com)
- **AND** replying to the email addresses `kari@example.com`

#### Scenario: Global admin resends one link
- **WHEN** a global admin named Alf with the verified email `alf@example.com` sends Per his scoring link
- **THEN** Per's email says that it was sent by Alf (alf@example.com)

#### Scenario: Admin without a display name
- **WHEN** the sending admin's login has no name
- **THEN** the email names the admin by their verified email address only

#### Scenario: Signup email is not from an admin
- **WHEN** a guest signs up and gets their scoring link by email
- **THEN** the email names no admin and has no admin Reply-To

### Requirement: What to do in the current state
Next to the lifecycle, the dashboard SHALL show a "What now?" panel that explains the current state in one sentence and lists what the admin does in it, with figures from the event and links to where it is done:
- `Setup`: the number of beers (link to the Beers page) and tasters (link to the Tasters page), whether the minimum for opening scoring is met and otherwise what is missing, and a link to the signup QR code.
- `Scoring`: how many scores are given out of the total (beers × tasters) and how many tasters have scored every beer.
- `Closed`: how many scores are missing, or that all scores are in, and links to check the results and to send a test email before presenting.
- `Presented`: a link to the results, and whether the results email has been sent (when, and to how many) or not yet.

#### Scenario: Setup not ready
- **WHEN** the admin opens the dashboard of an event in `Setup` with 3 beers and 1 taster
- **THEN** the panel shows 3 beers and 1 taster with links to the Beers and Tasters pages
- **AND** it says that at least two tasters are needed to open scoring

#### Scenario: Scoring progress
- **WHEN** the admin opens the dashboard of an event in `Scoring` with 4 beers and 3 tasters, where 9 scores are given and one taster has scored all 4 beers
- **THEN** the panel shows that 9 of 12 scores are given and that 1 of 3 tasters has scored every beer

#### Scenario: Closed with missing scores
- **WHEN** the admin opens the dashboard of an event in `Closed` with 2 missing scores
- **THEN** the panel says that 2 scores are missing and links to the results and the test email

#### Scenario: Presented and sent
- **WHEN** the admin opens the dashboard of an event in `Presented` whose results email was sent to 4 tasters
- **THEN** the panel links to the results and shows when the results email was sent and that 4 emails were sent

#### Scenario: Localized panel
- **WHEN** the dashboard is shown in Norwegian
- **THEN** the lifecycle descriptions, step statuses and the panel texts are in Norwegian

