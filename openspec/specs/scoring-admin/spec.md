# scoring-admin Specification

## Purpose

Gives the administrator of a beer tasting a protected web dashboard to run scoring: open and finish it, follow progress, hand out taster links, and correct any taster's scores.

## Requirements

### Requirement: Admin authorization
A user SHALL be an admin only when logged in with a verified email address that is in the configured admin list. The event GUID or short name SHALL NOT grant admin access. Every admin page and admin action SHALL check this on the server.

#### Scenario: Configured admin
- **WHEN** a user logged in with a verified email that is in the admin list opens `/{beerTasteGuid}/admin`
- **THEN** the admin dashboard is shown

#### Scenario: Not logged in
- **WHEN** a user who is not logged in opens `/{beerTasteGuid}/admin`
- **THEN** the dashboard is not shown and the user is asked to log in

#### Scenario: Logged in but not admin
- **WHEN** a logged-in user whose email is not in the admin list opens `/{beerTasteGuid}/admin` or posts an admin action
- **THEN** the request is refused with status 403 and nothing is changed

#### Scenario: Unverified email
- **WHEN** a user is logged in with an email in the admin list that the identity provider reports as not verified
- **THEN** the user is not treated as admin

### Requirement: Admin actions are protected against forgery
Every admin action that changes data SHALL be a POST that requires a valid anti-forgery token.

#### Scenario: Forged request
- **WHEN** an admin action POST arrives without a valid anti-forgery token
- **THEN** it is rejected and nothing is changed

### Requirement: Lifecycle controls
The dashboard SHALL show the event's scoring state and offer only the transitions allowed from that state: "Open scoring" in `Setup`, "Finish scoring" in `Scoring`, "Reopen scoring" and "Mark as presented" in `Closed`, and "Back to closed" in `Presented`. Finishing scoring while scores are missing SHALL require an explicit confirmation that states how many scores are missing.

#### Scenario: Finish with missing scores
- **WHEN** the admin taps "Finish scoring" and 5 scores are still missing
- **THEN** the admin is asked to confirm, and told that 5 scores are missing
- **AND** the state only changes after the admin confirms

#### Scenario: Present the results
- **WHEN** the admin taps "Mark as presented" for an event in `Closed`
- **THEN** the event's state becomes `Presented`
- **AND** the dashboard offers "Back to closed"

### Requirement: Score matrix
The dashboard SHALL show a matrix of beers by tasters with every current score, clearly marking missing scores. It SHALL show per taster how many beers they have scored out of the total.

#### Scenario: Progress during scoring
- **WHEN** the admin opens the dashboard while Ola has scored 10 of 12 beers
- **THEN** Ola's column shows 10 / 12 and the two missing scores are marked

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

### Requirement: Open as taster
For each taster the dashboard SHALL offer a way to open that taster's scoring page, so the admin can help a taster enter scores on any device.

#### Scenario: Admin helps a taster
- **WHEN** the admin chooses "Open as Per"
- **THEN** Per's scoring page opens, and scores entered there are stored as Per's

### Requirement: Distributing taster links
For each taster the dashboard SHALL show their personal scoring link as a QR code and as a link that can be copied. Taster links SHALL be shown only to admins.

#### Scenario: Taster scans QR code
- **WHEN** a taster scans their QR code on the admin's screen
- **THEN** their phone opens their own scoring page

### Requirement: Emailing taster links
When email is configured, the admin SHALL be able to email tasters their personal scoring link, to one taster or, after an explicit confirmation, to all tasters with an email address. This SHALL only be possible in `Setup` or `Scoring`. The email SHALL use the dashboard's language, and the dashboard SHALL report emails that could not be sent.

#### Scenario: Send links to all tasters
- **WHEN** the admin chooses "Send links by email to all tasters" for an event with 4 tasters, where Per has no email address
- **THEN** the admin is asked to confirm sending to 3 tasters and told that Per has no email address
- **AND** nothing is sent until the admin confirms
- **AND** after confirming, each of the 3 tasters gets an email with their own scoring link

#### Scenario: Resend to one taster
- **WHEN** the admin chooses "Send by email" for Kari
- **THEN** only Kari gets an email with their scoring link

#### Scenario: Sending fails
- **WHEN** the mail server cannot be reached while sending to Kari
- **THEN** the dashboard says that the email to Kari could not be sent

#### Scenario: Scoring finished
- **WHEN** the event is `Closed`
- **THEN** the dashboard offers no way to email links, and a send request is refused

#### Scenario: Results presented
- **WHEN** the event is `Presented`
- **THEN** the dashboard offers no way to email links, and a send request is refused

### Requirement: Fresh data for events in progress
Pages showing an event's scores, results or scoring state SHALL reflect any score or state change made through the web within a few seconds, regardless of caching.

#### Scenario: Results after a correction
- **WHEN** the admin corrects a score and then opens a results page for the event
- **THEN** the results include the corrected score

### Requirement: Admin link on event pages
When the viewer is an admin, every event page (the event page and its beers, tasters, scores and results pages) SHALL show a navigation link to the event's admin dashboard. Viewers who are not admins SHALL NOT see the link.

#### Scenario: Admin browses the results
- **WHEN** an admin opens `/{beerTasteGuid}/results`
- **THEN** the navigation contains a link to `/{beerTasteGuid}/admin`

#### Scenario: Taster browses the beers
- **WHEN** a viewer who is not logged in, or is logged in but not an admin, opens `/{beerTasteGuid}/beers`
- **THEN** the page has no link to `/{beerTasteGuid}/admin`

### Requirement: Localized dashboard
All dashboard text SHALL be available in English and Norwegian, chosen in the same way as the rest of the site.

#### Scenario: Norwegian admin
- **WHEN** the admin's language is Norwegian
- **THEN** all dashboard labels, buttons and messages are in Norwegian
