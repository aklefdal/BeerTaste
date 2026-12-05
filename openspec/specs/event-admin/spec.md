# event-admin Specification

## Purpose

Lets each event have one assigned admin besides the global admins, with full admin rights for that event only.

## Requirements

### Requirement: Admin for an event
A user SHALL be admin for an event when they are logged in with a verified email address that either is in the configured admin list (a global admin) or equals the event's assigned admin email (the event admin). Emails SHALL be compared trimmed and case-insensitively. A user without a verified email SHALL NOT be admin for any event. Being admin for one event SHALL NOT make a user admin for any other event.

#### Scenario: Assigned event admin
- **WHEN** the event "jul2026" has the assigned admin email `kari@example.com` and Kari logs in with the verified email `Kari@Example.com`
- **THEN** Kari is admin for "jul2026"

#### Scenario: Event admin on another event
- **WHEN** Kari is the assigned admin of "jul2026" only, and opens `/{guid}/admin` for the event "paske2027"
- **THEN** the request is refused with status 403 and nothing is changed

#### Scenario: Global admin on any event
- **WHEN** a user whose verified email is in the configured admin list opens the admin dashboard of an event that has another assigned admin
- **THEN** the dashboard is shown

#### Scenario: Unverified email matches the event admin
- **WHEN** a user logs in with the event's admin email but the identity provider reports the email as not verified
- **THEN** the user is not admin for the event

### Requirement: At most one event admin
An event SHALL have no assigned admin or exactly one assigned admin, identified by an email address. An event created on the web SHALL have its creator's verified email address as its assigned admin. Events created before this change, and new events created by the Console, SHALL have no assigned admin, and only global admins are admin for them.

#### Scenario: Existing event without an assigned admin
- **WHEN** a logged-in user who is not a global admin opens the admin dashboard of an event that has no assigned admin
- **THEN** the request is refused with status 403

#### Scenario: Event created on the web
- **WHEN** Kari, logged in with the verified email `kari@example.com`, creates an event on the homepage
- **THEN** the event's assigned admin is `kari@example.com`

#### Scenario: Replacing the event admin
- **WHEN** a global admin changes the event admin email from `kari@example.com` to `per@example.com`
- **THEN** Per is admin for the event
- **AND** Kari is no longer admin for the event, also in a session she already had open

### Requirement: Only global admins assign the event admin
Only a global admin SHALL be able to set, change or clear an event's admin email. The event admin SHALL see who is assigned but SHALL NOT be able to change it. The admin email SHALL be a valid email address, or empty to clear the assignment.

#### Scenario: Global admin assigns an admin
- **WHEN** a global admin sets the admin email of an event to `kari@example.com` and saves
- **THEN** `kari@example.com` is the event's admin

#### Scenario: Event admin tries to change the assignment
- **WHEN** the event admin posts a change of the event's admin email
- **THEN** the admin email is left unchanged and the user is told that only global admins can change it

#### Scenario: Invalid admin email
- **WHEN** a global admin enters `kari@` as the admin email
- **THEN** nothing is saved and an "invalid email address" message is shown

#### Scenario: Clearing the assignment
- **WHEN** a global admin empties the admin email and saves
- **THEN** the event has no assigned admin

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
