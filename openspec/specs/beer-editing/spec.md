# beer-editing Specification

## Purpose

Lets admins of an event correct, add and remove beers on the Beers page, within the limits of the event lifecycle.

## Requirements

### Requirement: Edit beers on the Beers page
When the viewer is admin for the event (a global admin or the event's assigned admin) and the event is in a state where beers can be edited, the Beers page (`/{beerTasteGuid}/beers`) SHALL show an edit icon in the last column of each beer row. Choosing it SHALL switch that row to edit mode: the name, type, origin, producer, ABV, volume, price and packaging cells become input fields with the current values, and the last column shows a save icon and a cancel icon. Cancelling SHALL return to the read-only row without changes. At most one row SHALL be in edit mode at a time. A beer's id SHALL NOT be editable. The edit mode SHALL work without JavaScript. Viewers who are not admin for the event SHALL see the beer list read-only, without icons or input fields, even if they ask for edit mode in the URL.

#### Scenario: Admin corrects a price
- **WHEN** an admin for the event clicks the edit icon of beer 3, changes the price from 39.90 to 42.50 and clicks save
- **THEN** the Beers page shows 42.50 for beer 3 in a read-only row and beer 3 keeps its id

#### Scenario: Edit row shows inputs in the table
- **WHEN** an admin for the event clicks the edit icon of beer 3
- **THEN** the row of beer 3 shows input fields with its current values, its id as plain text, and save and cancel icons, while the other rows stay read-only

#### Scenario: Cancel an edit
- **WHEN** an admin for the event has beer 3 in edit mode, changes the name and clicks cancel
- **THEN** beer 3 is shown read-only with its stored name and nothing is saved

#### Scenario: Visitor sees no forms
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/beers`
- **THEN** the beers are listed without edit, delete or add controls

#### Scenario: Visitor asks for edit mode
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/beers?edit=3`
- **THEN** the beers are listed read-only without input fields

### Requirement: Beer edits depend on state
Beer details SHALL be editable while the event is in `Setup`, `Scoring` or `Closed`, and SHALL NOT be editable in `Presented`. Beers SHALL only be added or removed while the event is in `Setup`. The Beers page SHALL only show the controls for actions that the current state allows: the edit icon in `Setup`, `Scoring` and `Closed`; the delete icon and the "Add beer" button only in `Setup`. A request for an edit mode that the state does not allow SHALL show the read-only row. A refused edit SHALL leave stored data unchanged and tell the admin why.

#### Scenario: Edit during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event changes the name of beer 2
- **THEN** the name is changed and every score for beer 2 is kept

#### Scenario: Controls during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event opens the Beers page
- **THEN** each beer row has an edit icon, and there are no delete icons and no "Add beer" button

#### Scenario: No controls when presented
- **WHEN** the event is `Presented` and an admin for the event opens the Beers page
- **THEN** the beers are listed without edit, delete or add controls, and the admin is told that beers cannot be changed after the results are presented

#### Scenario: Edit refused when presented
- **WHEN** the event is `Presented` and an admin for the event posts a change to beer 2
- **THEN** nothing is changed and the admin is told that beers cannot be changed after the results are presented

#### Scenario: Add refused during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event posts a new beer
- **THEN** no beer is added and the admin is told that beers can only be added or removed in Setup

### Requirement: Adding a beer
In `Setup`, an admin for the event SHALL be able to add a beer with the same fields. The Beers page SHALL show an "Add beer" button below the table. Choosing it SHALL add a new row at the bottom of the table with empty input fields and save and cancel icons. The new beer SHALL get the id one higher than the highest existing id in the event, or 1 if the event has no beers.

#### Scenario: Add row at the bottom
- **WHEN** an admin for the event clicks "Add beer" in `Setup`
- **THEN** a new row with empty input fields and save and cancel icons is shown below the last beer

#### Scenario: Add to an event with beers 1 to 8
- **WHEN** an admin for the event adds "Nøgne Ø Porter" to an event with beers 1 to 8
- **THEN** the beer is stored with id 9 and shown as the last row of the table

#### Scenario: First beer
- **WHEN** an admin for the event adds a beer to an event without beers
- **THEN** the beer is stored with id 1

### Requirement: Removing a beer
In `Setup`, an admin for the event SHALL be able to remove a beer with the delete icon in its row, after confirming. The confirmation SHALL be shown in the beer's own row and name the beer. Other beers SHALL keep their ids.

#### Scenario: Remove asks for confirmation
- **WHEN** an admin for the event clicks the delete icon of beer 4
- **THEN** beer 4 is not removed yet and the row of beer 4 asks to confirm removing beer 4, with a confirm and a cancel control

#### Scenario: Cancel removal
- **WHEN** an admin for the event cancels the confirmation for beer 4
- **THEN** beer 4 is still listed and nothing is removed

#### Scenario: Confirmed removal
- **WHEN** an admin for the event confirms removing beer 4 of beers 1 to 6
- **THEN** beers 1, 2, 3, 5 and 6 remain with unchanged ids

### Requirement: Beer validation
The name SHALL be required and at most 100 characters. Type, origin, producer and packaging SHALL be at most 100 characters each and MAY be empty. ABV SHALL be a number from 0 to 100, volume a number above 0 and at most 100 liters, and price a number of 0 or more. Numbers SHALL be accepted with either a comma or a period as decimal separator. Invalid input SHALL NOT change any stored beer. The admin SHALL be told which field is wrong, and the row SHALL stay in edit mode (or the add row stay open) with the values that were entered and the invalid fields marked.

#### Scenario: Norwegian decimal comma
- **WHEN** an admin for the event enters ABV "6,5" and volume "0,33"
- **THEN** the beer is stored with ABV 6.5 and volume 0.33

#### Scenario: Missing name
- **WHEN** an admin for the event saves a beer with an empty name
- **THEN** nothing is saved and a "name is required" message is shown

#### Scenario: Volume zero
- **WHEN** an admin for the event enters volume "0"
- **THEN** nothing is saved and an "invalid volume" message is shown

#### Scenario: Entered values are kept
- **WHEN** an admin for the event edits beer 3, changes the name to "Lervig Lucky Jack" and the ABV to "abc", and saves
- **THEN** nothing is saved, and the row of beer 3 is still in edit mode with "Lervig Lucky Jack" and "abc" in its fields and the ABV field marked as invalid

#### Scenario: Invalid new beer keeps the add row
- **WHEN** an admin for the event fills in the add row with a name and price "-5" and saves
- **THEN** no beer is added, and the add row is still shown with the entered values and the price field marked as invalid

### Requirement: Beer changes are visible at once
After a beer is edited, added or removed, the Beers page, the admin dashboard, the scoring pages and the results SHALL show the change without waiting for cached data to expire.

#### Scenario: Results after a rename
- **WHEN** an admin for the event renames beer 5 while the event is `Closed` and then opens the best beers results
- **THEN** beer 5 is shown with its new name

### Requirement: Beer edits are protected
Every beer edit, add and remove SHALL be a POST that requires a valid anti-forgery token and is checked on the server to come from an admin for the event.

#### Scenario: Non-admin posts a beer change
- **WHEN** a logged-in user who is not admin for the event posts a change to a beer
- **THEN** the request is refused with status 403 and nothing is changed

### Requirement: Localized beer editing
All text of the beer forms, their icon labels and their messages SHALL be available in English and Norwegian.

#### Scenario: Norwegian admin
- **WHEN** the admin's language is Norwegian
- **THEN** the labels, icon tooltips, buttons, confirmation and messages of the beer forms are in Norwegian

### Requirement: Accessible icon controls
The edit, delete, save, cancel and add controls SHALL be shown as icons. Each icon control SHALL have an accessible name and a tooltip that says what it does and, for row controls, which beer it applies to (for example "Edit beer 3"). Each input field in an edit row SHALL have an accessible label naming the field. The icons SHALL be part of the page itself (no external icon font or script).

#### Scenario: Screen reader names the edit icon
- **WHEN** a screen reader user focuses the edit icon of beer 3
- **THEN** it is announced as "Edit beer 3" (or "Rediger øl 3" in Norwegian)

#### Scenario: Input fields have labels
- **WHEN** a screen reader user focuses the ABV field in the edit row of beer 3
- **THEN** the field is announced with the label ABV
