# Spec Delta

## ADDED Requirements

### Requirement: Admin link on event pages
When the viewer is an admin, every event page (the event page and its beers, tasters, scores and results pages) SHALL show a navigation link to the event's admin dashboard. Viewers who are not admins SHALL NOT see the link.

#### Scenario: Admin browses the results
- **WHEN** an admin opens `/{beerTasteGuid}/results`
- **THEN** the navigation contains a link to `/{beerTasteGuid}/admin`

#### Scenario: Taster browses the beers
- **WHEN** a viewer who is not logged in, or is logged in but not an admin, opens `/{beerTasteGuid}/beers`
- **THEN** the page has no link to `/{beerTasteGuid}/admin`

## MODIFIED Requirements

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
