# Spec Delta

## ADDED Requirements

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

### Requirement: Admin edits taster details
In `Setup`, `Scoring` and `Closed`, the admin SHALL be able to change a taster's name, email address and birth year from the dashboard. The name SHALL follow the signup name rules and stay unique within the event. The email address and birth year MAY be left empty, but when given they SHALL be valid. In `Presented` editing SHALL be refused.

#### Scenario: Fixing a typo in an email address
- **WHEN** the admin changes Kari's email address from "kari@exmaple.com" to "kari@example.com"
- **THEN** the stored email address is "kari@example.com"
- **AND** later taster links and the results email go to the new address

#### Scenario: Making a name recognisable
- **WHEN** the admin renames the taster "Beerlover69" to "Per H." while the event is in `Scoring`
- **THEN** the taster is shown as "Per H." on the dashboard, the tasters page and in the results
- **AND** Per's existing scores and scoring link are kept

#### Scenario: Name already used
- **WHEN** the admin renames "Per" to "Ola" and "Ola" is already a taster in the event
- **THEN** nothing is changed and the admin is told the name is already taken

#### Scenario: Invalid value
- **WHEN** the admin enters the birth year 3025
- **THEN** nothing is changed and the admin is told the birth year is not valid

#### Scenario: Editing after presentation
- **WHEN** the event is `Presented` and the admin submits a change to a taster
- **THEN** nothing is changed and the admin is told to take the event back to `Closed` first

### Requirement: Admin removes a taster
In `Setup` only, the admin SHALL be able to remove a taster from the dashboard after an explicit confirmation that names the taster. The removed taster's scoring link SHALL stop working. In other states removing SHALL be refused.

#### Scenario: Removing a joke registration
- **WHEN** the admin chooses "Remove" for the taster "Test test" in `Setup` and confirms
- **THEN** the taster is no longer in the event
- **AND** opening their old scoring link shows a "link not valid" page

#### Scenario: Remove needs confirmation
- **WHEN** the admin chooses "Remove" for a taster
- **THEN** the admin is asked to confirm, and nothing is removed until the admin confirms

#### Scenario: Removing after scoring opened
- **WHEN** the event is in `Scoring` and a request to remove a taster arrives
- **THEN** nothing is removed and the admin is told tasters can only be removed before scoring opens
