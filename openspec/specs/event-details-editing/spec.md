# event-details-editing Specification

## Purpose

Lets admins of an event edit its description and date, and global admins assign its event admin, on the event's Home page.

## Requirements

### Requirement: Edit event details on the Home page
When the viewer is admin for the event, the event's Home page (`/{beerTasteGuid}`) SHALL show a form to edit the event's description and date. The form SHALL work without JavaScript. Viewers who are not admin for the event SHALL see the details read-only and no form. The short name SHALL be shown read-only to everyone.

#### Scenario: Admin edits the description
- **WHEN** an admin for the event changes the description to "Christmas tasting 2026" on the Home page and saves
- **THEN** the Home page shows "Christmas tasting 2026"

#### Scenario: Visitor sees no form
- **WHEN** a viewer who is not logged in opens `/{beerTasteGuid}`
- **THEN** the page shows the short name, description and date without an edit form

#### Scenario: Short name is not editable
- **WHEN** an admin for the event opens the Home page
- **THEN** the short name is shown without an input to change it

### Requirement: Event admin email on the Home page
For a global admin, the Home page edit form SHALL also contain the event admin email. For the event admin, the Home page SHALL show the assigned admin email read-only. Viewers who are not admin for the event SHALL NOT see the admin email.

#### Scenario: Global admin sees the admin field
- **WHEN** a global admin opens the Home page of an event
- **THEN** the edit form has a field with the current event admin email, empty if none is assigned

#### Scenario: Event admin sees the assignment read-only
- **WHEN** the event admin opens the Home page
- **THEN** their own email is shown as the event admin without an input to change it

#### Scenario: Visitor does not see the admin email
- **WHEN** a viewer who is not admin for the event opens the Home page
- **THEN** the page does not contain the event admin email

### Requirement: Event details validation
The description SHALL be at most 200 characters and MAY be empty. The date SHALL be a valid calendar date. Invalid input SHALL NOT change any stored value, and the admin SHALL be told what is wrong.

#### Scenario: Invalid date
- **WHEN** an admin for the event posts the date "2026-13-40"
- **THEN** nothing is saved and an "invalid date" message is shown

#### Scenario: Description too long
- **WHEN** an admin for the event posts a description of 201 characters
- **THEN** nothing is saved and a "description too long" message is shown

### Requirement: Event details can be edited in every state
Description, date and event admin SHALL be editable in every scoring state, including `Presented`, and editing them SHALL NOT change the scoring state, beers, tasters or scores.

#### Scenario: Fixing the date after presentation
- **WHEN** an admin for the event changes the date while the event is `Presented`
- **THEN** the date is changed and the event is still `Presented`

### Requirement: Event detail changes are visible at once
After a change to the event details or the event admin, every page of the event SHALL show the new values, and admin rights SHALL follow the new assignment, without waiting for cached data to expire.

#### Scenario: New admin gets access at once
- **WHEN** a global admin assigns `per@example.com` as event admin and Per then opens `/{beerTasteGuid}/admin`
- **THEN** the dashboard is shown

### Requirement: Event detail edits are protected
Saving event details SHALL be a POST that requires a valid anti-forgery token and is checked on the server to come from an admin for the event.

#### Scenario: Forged request
- **WHEN** a request to save event details arrives without a valid anti-forgery token
- **THEN** it is rejected and nothing is changed

#### Scenario: Non-admin posts details
- **WHEN** a logged-in user who is not admin for the event posts new event details
- **THEN** the request is refused with status 403 and nothing is changed

### Requirement: Localized event editing
All text of the event edit form and its messages SHALL be available in English and Norwegian.

#### Scenario: Norwegian admin
- **WHEN** the admin's language is Norwegian
- **THEN** the labels, button and messages of the event edit form are in Norwegian
