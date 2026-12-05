# event-creation Specification

## Purpose

Lets logged-in users with a verified email create their own events on the homepage and become their event admin, and lists the events each user looks after.

## Requirements

### Requirement: Homepage for visitors
For a viewer who is not logged in, the homepage (`/`) SHALL invite them to log in to create their own event, with the login button, and SHALL NOT show the create form or any event. The homepage SHALL NOT show the old welcome text that asked the viewer to navigate to `/{beerTasteGuid}`.

#### Scenario: Visitor opens the homepage
- **WHEN** a viewer who is not logged in opens `/`
- **THEN** the page says "Log in to create your event" and shows the login button
- **AND** the page has no form to create an event and no list of events

#### Scenario: Old welcome text is gone
- **WHEN** any viewer opens `/`
- **THEN** the page does not contain "navigate to" or `/{beerTasteGuid}`

### Requirement: Create an event on the homepage
A logged-in user with a verified email address SHALL see a form on the homepage to create an event with a short name, a description and a date. The form SHALL work without JavaScript and SHALL be protected against forgery. A valid submission SHALL create the event in `Setup` with no beers and no tasters, assign the creator's verified email address as its event admin, and take the creator to the new event's admin dashboard.

#### Scenario: User creates an event
- **WHEN** Kari, logged in with the verified email `kari@example.com`, submits the short name "jul2026", the description "Christmas tasting" and the date 2026-12-18
- **THEN** an event "jul2026" exists in `Setup` with that description and date, no beers and no tasters
- **AND** `kari@example.com` is its event admin
- **AND** Kari is redirected to the event's admin dashboard

#### Scenario: Creator is admin only for their own event
- **WHEN** Kari has created "jul2026" and opens the admin dashboard of another event she is not admin for
- **THEN** the request is refused with status 403

#### Scenario: Not logged in
- **WHEN** a request to create an event arrives from a viewer who is not logged in
- **THEN** no event is created and the request is refused with status 401

#### Scenario: Forged request
- **WHEN** a request to create an event arrives without a valid anti-forgery token
- **THEN** no event is created

#### Scenario: Global admin creates an event
- **WHEN** a global admin creates an event
- **THEN** the global admin's verified email is the event's admin email

### Requirement: Verified email needed to create an event
A logged-in user without a verified email address SHALL NOT be able to create an event, because the event admin is identified by a verified email address. The homepage SHALL tell them so instead of showing the form.

#### Scenario: Unverified user opens the homepage
- **WHEN** a user whose login has no verified email address opens `/`
- **THEN** the page says that a verified email address is needed to create an event, and shows no create form

#### Scenario: Unverified user posts the form
- **WHEN** a user without a verified email address posts the create form
- **THEN** no event is created and the request is refused with status 403

### Requirement: Event input validation
The short name SHALL be 2 to 40 characters and contain only the letters a–z or A–Z, digits, `-` and `_`. It SHALL be unique among all events, compared case-insensitively. The description SHALL be at most 200 characters and MAY be empty. The date SHALL be a valid calendar date. Leading and trailing spaces SHALL be ignored. On invalid input no event SHALL be created, the form SHALL be shown again with the entered values, and every problem SHALL be named.

#### Scenario: Short name already used
- **WHEN** an event "Jul2026" exists and a user submits the short name "jul2026"
- **THEN** no event is created and the form says that the short name is already taken

#### Scenario: Short name with invalid characters
- **WHEN** a user submits the short name "jul 2026/ølsmaking"
- **THEN** no event is created and the form says which characters are allowed

#### Scenario: Several errors at once
- **WHEN** a user submits an empty short name and the date "2026-13-40"
- **THEN** no event is created and the form names both the missing short name and the invalid date
- **AND** the entered description is still in the form

### Requirement: The user's events on the homepage
For a logged-in user, the homepage SHALL list the events the user is admin for, with each event's short name, description and date, a link to its Home page and a link to its admin dashboard, newest date first. The list SHALL contain the events whose admin email equals the user's verified email (trimmed, case-insensitive). For a global admin it SHALL also contain every event that has no assigned admin, but SHALL NOT contain events assigned to another admin. A user with no listed event SHALL see no list.

#### Scenario: Event admin sees their events
- **WHEN** Kari is the event admin of "jul2026" and "paske2027" and opens `/`
- **THEN** the page lists "paske2027" and "jul2026", in that order, each with links to its Home page and admin dashboard
- **AND** no other event is listed

#### Scenario: Global admin sees their own events and events without an admin
- **WHEN** a global admin with the verified email `alf@example.com` opens `/`, and the events are "jul2026" (admin `kari@example.com`), "fest2026" (admin `alf@example.com`) and "gammel2019" (no assigned admin, created by the Console)
- **THEN** "fest2026" and "gammel2019" are listed
- **AND** "jul2026" is not listed

#### Scenario: Event assigned away leaves the global admin's list
- **WHEN** a global admin assigns `per@example.com` as event admin of an event that had no assigned admin, and then opens `/`
- **THEN** that event is no longer in the global admin's list
- **AND** the global admin can still open its admin dashboard

#### Scenario: New event appears at once
- **WHEN** Kari creates "jul2026" and then opens `/`
- **THEN** "jul2026" is in the list

### Requirement: Localized homepage
All homepage text, form labels and validation messages SHALL be available in English and Norwegian, chosen in the same way as the rest of the site.

#### Scenario: Norwegian visitor
- **WHEN** a visitor whose language is Norwegian opens `/`
- **THEN** the invitation to log in and create an event is in Norwegian
