# taster-editing Specification

## Purpose

Lets admins of an event edit, add and remove tasters in the table on the Tasters page, within the limits of the event lifecycle.

## Requirements

### Requirement: Edit tasters on the Tasters page
When the viewer is admin for the event (a global admin or the event's assigned admin) and the event is in a state where tasters can be edited, the Tasters page (`/{beerTasteGuid}/tasters`) SHALL show an edit icon in the last column of each taster row. Choosing it SHALL switch that row to edit mode: the name, email and birth year cells become input fields with the current values (the full email address), and the last column shows a save icon and a cancel icon. Cancelling SHALL return to the read-only row without changes. At most one row SHALL be in edit mode at a time. The edit mode SHALL work without JavaScript. Viewers who are not admin for the event SHALL see the taster list read-only, without icons or input fields, even if they ask for edit mode in the URL.

#### Scenario: Admin fixes an email address
- **WHEN** an admin for the event clicks the edit icon of Kari, changes her email address from "kari@exmaple.com" to "kari@example.com" and clicks save
- **THEN** the stored email address is "kari@example.com", the Tasters page shows Kari in a read-only row, and later taster links and the results email go to the new address

#### Scenario: Edit row shows inputs in the table
- **WHEN** an admin for the event clicks the edit icon of Kari
- **THEN** the row of Kari shows input fields with her name, full email address and birth year, and save and cancel icons, while the other rows stay read-only

#### Scenario: Cancel an edit
- **WHEN** an admin for the event has Kari in edit mode, changes the name and clicks cancel
- **THEN** Kari is shown read-only with her stored name and nothing is saved

#### Scenario: Rename keeps scores and link
- **WHEN** an admin for the event renames "Beerlover69" to "Per H." in the table while the event is in `Scoring`
- **THEN** the taster is shown as "Per H." on the Tasters page, the dashboard and in the results, and Per's existing scores and scoring link are kept

#### Scenario: Visitor sees no forms
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/tasters`
- **THEN** the tasters are listed without edit, delete or add controls

#### Scenario: Visitor asks for edit mode
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/tasters?edit=Kari`
- **THEN** the tasters are listed read-only without input fields

### Requirement: Emails stay masked in read-only rows
Read-only taster rows SHALL show email addresses masked, for every viewer including admins of the event. Only the input of a row in edit mode SHALL contain the full email address.

#### Scenario: Admin views the list
- **WHEN** an admin for the event opens the Tasters page without edit mode
- **THEN** every email address in the table is masked

### Requirement: Taster edits depend on state
Taster details SHALL be editable while the event is in `Setup`, `Scoring` or `Closed`, and SHALL NOT be editable in `Presented`. Tasters SHALL only be added or removed by the admin while the event is in `Setup`. The Tasters page SHALL only show the controls for actions that the current state allows: the edit icon in `Setup`, `Scoring` and `Closed`; the delete icon and the "Add taster" link only in `Setup`. A request for an edit mode that the state does not allow SHALL show the read-only row. A refused change SHALL leave stored data unchanged and tell the admin why.

#### Scenario: Controls during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event opens the Tasters page
- **THEN** each taster row has an edit icon, and there are no delete icons and no "Add taster" link

#### Scenario: No controls when presented
- **WHEN** the event is `Presented` and an admin for the event opens the Tasters page
- **THEN** the tasters are listed without edit, delete or add controls, and the admin is told to take the event back to `Closed` to change tasters

#### Scenario: Edit refused when presented
- **WHEN** the event is `Presented` and an admin for the event posts a change to a taster
- **THEN** nothing is changed and the admin is told to take the event back to `Closed` first

#### Scenario: Removal refused during Scoring
- **WHEN** the event is in `Scoring` and a request to remove a taster arrives
- **THEN** nothing is removed and the admin is told tasters can only be removed before scoring opens

#### Scenario: Add refused during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event posts a new taster
- **THEN** no taster is added and the admin is told tasters can only be added before scoring opens

### Requirement: Adding a taster
In `Setup`, an admin for the event SHALL be able to add a taster. The Tasters page SHALL show an "Add taster" link below the table. Choosing it SHALL add a new row at the bottom of the table with empty name, email and birth year fields and save and cancel icons. The name SHALL be required; the email address and birth year MAY be left empty. The new taster SHALL get a new personal scoring link. No email SHALL be sent when the admin adds a taster.

#### Scenario: Add row at the bottom
- **WHEN** an admin for the event clicks "Add taster" in `Setup`
- **THEN** a new row with empty input fields and save and cancel icons is shown below the last taster

#### Scenario: Add a guest without email
- **WHEN** an admin for the event adds the taster "Ola" with no email address and no birth year
- **THEN** Ola is stored without email and birth year, is listed on the Tasters page, and has a working scoring link on the dashboard

#### Scenario: Email already used
- **WHEN** an admin for the event adds a taster with the email address of an existing taster in the event
- **THEN** no taster is added, and the add row is still shown with the entered values and the email field marked as invalid

### Requirement: Removing a taster
In `Setup`, an admin for the event SHALL be able to remove a taster with the delete icon in its row, after confirming. The confirmation SHALL be shown in the taster's own row and name the taster. The removed taster's scoring link SHALL stop working.

#### Scenario: Remove asks for confirmation
- **WHEN** an admin for the event clicks the delete icon of "Test test"
- **THEN** the taster is not removed yet and the row of "Test test" asks to confirm removing "Test test", with a confirm and a cancel control

#### Scenario: Cancel removal
- **WHEN** an admin for the event cancels the confirmation for "Test test"
- **THEN** "Test test" is still listed and nothing is removed

#### Scenario: Confirmed removal
- **WHEN** an admin for the event confirms removing "Test test" in `Setup`
- **THEN** the taster is no longer in the event, and opening their old scoring link shows a "link not valid" page

### Requirement: Taster validation
The name SHALL follow the signup name rules (required, at most 40 characters, none of `| / \ # ?` or control characters) and SHALL be unique within the event, compared case-insensitively and trimmed. The email address and birth year MAY be empty, but when given they SHALL be valid. When adding, the email address SHALL NOT already belong to another taster in the event. Invalid input SHALL NOT change any stored taster. The admin SHALL be told which field is wrong, and the row SHALL stay in edit mode (or the add row stay open) with the values that were entered and the invalid fields marked.

#### Scenario: Name already used
- **WHEN** an admin for the event renames "Per" to "ola" and "Ola" is already a taster in the event
- **THEN** nothing is changed, and the row of Per is still in edit mode with "ola" in the name field, the name field marked as invalid and a "name already taken" message

#### Scenario: Invalid birth year
- **WHEN** an admin for the event enters the birth year 3025 for Kari and saves
- **THEN** nothing is changed, and the row of Kari is still in edit mode with "3025" in the birth year field, the field marked as invalid and an "invalid birth year" message

#### Scenario: Several errors at once
- **WHEN** an admin for the event saves the add row with an empty name and the email "not-an-email"
- **THEN** no taster is added, and both the name and the email fields are marked as invalid with a message for each

### Requirement: Taster changes are visible at once
After a taster is edited, added or removed, the Tasters page, the dashboard, the scores page and the results SHALL show the change on the next request.

#### Scenario: Added taster gets a link
- **WHEN** an admin for the event adds "Ola" on the Tasters page
- **THEN** the row of Ola on the Tasters page has a copy icon and a QR code icon for Ola's scoring link, and Ola is a column in the dashboard's score matrix

### Requirement: Taster edits are protected
Every taster edit, add and remove request SHALL require a logged-in admin for the event and a valid anti-forgery token. Other requests SHALL be refused without changing anything.

#### Scenario: Forged add
- **WHEN** a request to add a taster arrives without a valid anti-forgery token
- **THEN** it is refused and no taster is added

#### Scenario: Not admin for the event
- **WHEN** a logged-in user who is not admin for the event posts a change to a taster
- **THEN** it is refused in the same way as other admin pages and nothing is changed

### Requirement: Localized taster editing
All text of the taster forms, their icon labels and their messages SHALL be available in English and Norwegian.

#### Scenario: Norwegian admin
- **WHEN** the admin's language is Norwegian
- **THEN** the labels, icon tooltips, links, confirmation and messages of the taster forms are in Norwegian

### Requirement: Accessible taster controls
The edit, delete, save, cancel, add, copy link, QR code and email controls SHALL be shown as icons that are part of the page itself. Each icon control SHALL have an accessible name and a tooltip that says what it does and, for row controls, which taster it applies to (for example "Edit Kari" or "Copy link of Kari"). Each input field in an edit or add row SHALL have an accessible label naming the field. A row in edit mode or asking to confirm a removal SHALL show only its save/confirm and cancel controls.

#### Scenario: Screen reader names the delete icon
- **WHEN** a screen reader user focuses the delete icon of Kari
- **THEN** it is announced as "Remove Kari" (or "Fjern Kari" in Norwegian)

#### Scenario: Screen reader names the QR code icon
- **WHEN** a screen reader user focuses the QR code icon of Kari
- **THEN** it is announced as showing the QR code of Kari's link

#### Scenario: Input fields have labels
- **WHEN** a screen reader user focuses the birth year field in the edit row of Kari
- **THEN** the field is announced with the label birth year

#### Scenario: Edit row hides link icons
- **WHEN** an admin for the event has Kari in edit mode
- **THEN** the row of Kari shows only the save and cancel icons, without copy, QR code or email icons
