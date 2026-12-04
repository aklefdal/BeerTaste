## MODIFIED Requirements

### Requirement: Event admin has the full dashboard for their event
The event admin SHALL be able to do everything a global admin can do on their event's pages and dashboard: change the scoring state, edit scores, send taster links and the results email, show the signup QR code, edit, add and remove tasters on the Tasters page, edit the event details and edit beers. The only exception is assigning the event admin.

#### Scenario: Event admin opens scoring
- **WHEN** the event admin opens scoring for their event in `Setup` that has beers and tasters
- **THEN** the event moves to `Scoring`

#### Scenario: Event admin sends the test results email
- **WHEN** the event admin sends the test results email for their event in `Closed`
- **THEN** the email is sent to the event admin's own verified email address

#### Scenario: Event admin adds a taster
- **WHEN** the event admin adds the taster "Ola" on the Tasters page of their event in `Setup`
- **THEN** Ola is added to the event with a scoring link
