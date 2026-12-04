## MODIFIED Requirements

### Requirement: Taster changes are visible at once
After a taster is edited, added or removed, the Tasters page, the dashboard, the scores page and the results SHALL show the change on the next request.

#### Scenario: Added taster gets a link
- **WHEN** an admin for the event adds "Ola" on the Tasters page
- **THEN** the row of Ola on the Tasters page has a copy icon and a QR code icon for Ola's scoring link, and Ola is a column in the dashboard's score matrix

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
