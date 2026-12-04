# beer-editing Specification

## Purpose

Lets admins of an event correct, add and remove beers on the Beers page, within the limits of the event lifecycle.

## Requirements

### Requirement: Edit beers on the Beers page
When the viewer is admin for the event, the Beers page (`/{beerTasteGuid}/beers`) SHALL let them edit each beer's name, type, origin, producer, ABV, volume, price and packaging. The forms SHALL work without JavaScript. Viewers who are not admin for the event SHALL see the beer list read-only. A beer's id SHALL NOT be editable.

#### Scenario: Admin corrects a price
- **WHEN** an admin for the event changes the price of beer 3 from 39.90 to 42.50 and saves
- **THEN** the Beers page shows 42.50 for beer 3 and beer 3 keeps its id

#### Scenario: Visitor sees no forms
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/beers`
- **THEN** the beers are listed without edit, add or remove controls

### Requirement: Beer edits depend on state
Beer details SHALL be editable while the event is in `Setup`, `Scoring` or `Closed`, and SHALL NOT be editable in `Presented`. Beers SHALL only be added or removed while the event is in `Setup`. A refused edit SHALL leave stored data unchanged and tell the admin why.

#### Scenario: Edit during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event changes the name of beer 2
- **THEN** the name is changed and every score for beer 2 is kept

#### Scenario: Edit refused when presented
- **WHEN** the event is `Presented` and an admin for the event posts a change to beer 2
- **THEN** nothing is changed and the admin is told that beers cannot be changed after the results are presented

#### Scenario: Add refused during Scoring
- **WHEN** the event is in `Scoring` and an admin for the event posts a new beer
- **THEN** no beer is added and the admin is told that beers can only be added or removed in Setup

### Requirement: Adding a beer
In `Setup`, an admin for the event SHALL be able to add a beer with the same fields. The new beer SHALL get the id one higher than the highest existing id in the event, or 1 if the event has no beers.

#### Scenario: Add to an event with beers 1 to 8
- **WHEN** an admin for the event adds "Nøgne Ø Porter" to an event with beers 1 to 8
- **THEN** the beer is stored with id 9

#### Scenario: First beer
- **WHEN** an admin for the event adds a beer to an event without beers
- **THEN** the beer is stored with id 1

### Requirement: Removing a beer
In `Setup`, an admin for the event SHALL be able to remove a beer after confirming. Other beers SHALL keep their ids.

#### Scenario: Remove asks for confirmation
- **WHEN** an admin for the event clicks remove for beer 4
- **THEN** beer 4 is not removed yet and the page asks to confirm removing beer 4

#### Scenario: Confirmed removal
- **WHEN** an admin for the event confirms removing beer 4 of beers 1 to 6
- **THEN** beers 1, 2, 3, 5 and 6 remain with unchanged ids

### Requirement: Beer validation
The name SHALL be required and at most 100 characters. Type, origin, producer and packaging SHALL be at most 100 characters each and MAY be empty. ABV SHALL be a number from 0 to 100, volume a number above 0 and at most 100 liters, and price a number of 0 or more. Numbers SHALL be accepted with either a comma or a period as decimal separator. Invalid input SHALL NOT change any stored beer, and the admin SHALL be told which field is wrong.

#### Scenario: Norwegian decimal comma
- **WHEN** an admin for the event enters ABV "6,5" and volume "0,33"
- **THEN** the beer is stored with ABV 6.5 and volume 0.33

#### Scenario: Missing name
- **WHEN** an admin for the event saves a beer with an empty name
- **THEN** nothing is saved and a "name is required" message is shown

#### Scenario: Volume zero
- **WHEN** an admin for the event enters volume "0"
- **THEN** nothing is saved and an "invalid volume" message is shown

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
All text of the beer forms and their messages SHALL be available in English and Norwegian.

#### Scenario: Norwegian admin
- **WHEN** the admin's language is Norwegian
- **THEN** the labels, buttons, confirmation and messages of the beer forms are in Norwegian
