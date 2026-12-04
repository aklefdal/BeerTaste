# taster-signup Specification

## Purpose

Lets guests register themselves as tasters for a beer tasting by scanning a QR code or opening a signup link, and takes them straight to their personal scoring page.

## Requirements

### Requirement: Public signup page
Every event SHALL have a signup page at `/{beerTasteGuid}/join` that does not require a login. It SHALL show the event's name and a form with name, email address and birth year. An unknown or malformed event GUID SHALL give a "not found" page with status 404.

#### Scenario: Guest opens the signup link
- **WHEN** a guest who is not logged in opens `/{beerTasteGuid}/join` for an event in `Setup`
- **THEN** the page shows the event's name and a form asking for name, email address and birth year

#### Scenario: Unknown event
- **WHEN** someone opens `/{beerTasteGuid}/join` with a GUID that is not an event
- **THEN** a "not found" page is shown with status 404

### Requirement: Signup only in Setup
The signup page SHALL accept registrations only while the event is in `Setup`. In `Scoring`, `Closed` and `Presented` it SHALL show no form and say that registration is closed, and a submitted registration SHALL be rejected without creating a taster.

#### Scenario: Registration after scoring has opened
- **WHEN** a guest opens the signup page or submits the form while the event is in `Scoring`
- **THEN** the page says that registration is closed
- **AND** no taster is created

### Requirement: Signup validation
The name SHALL be required, trimmed, at most 40 characters, and SHALL NOT contain `|`, `/`, `\`, `#`, `?` or control characters. The email address SHALL be required and have a valid shape. The birth year SHALL be required and be a whole year from 1900 to the current year. Invalid input SHALL show the form again with the entered values and a message for each invalid field, and SHALL NOT create a taster.

#### Scenario: Missing email
- **WHEN** a guest submits the name "Kari" and birth year 1985 with no email address
- **THEN** the form is shown again with "Kari" and 1985 filled in and a message that the email address is required
- **AND** no taster is created

#### Scenario: Invalid birth year
- **WHEN** a guest submits the birth year 3025
- **THEN** the form is shown again with a message that the birth year is not valid

#### Scenario: Name with a forbidden character
- **WHEN** a guest submits the name "Ola|Nordmann"
- **THEN** the form is shown again with a message that the name contains characters that are not allowed

### Requirement: Successful signup opens the personal scoring page
A valid registration SHALL create a taster in the event with the given name, email address and birth year and a new personal scoring token. It SHALL then redirect the guest to their own scoring page, which confirms the registration and, in `Setup`, says that scoring has not started yet.

#### Scenario: Guest registers
- **WHEN** a guest submits the name "Kari", a valid email address and birth year 1985 for an event in `Setup`
- **THEN** a taster "Kari" with that email address and birth year is added to the event
- **AND** the guest is redirected to Kari's personal scoring page
- **AND** the page says that Kari is registered and that scoring has not started yet

#### Scenario: Registered taster appears for the admin
- **WHEN** Kari has registered
- **THEN** Kari is listed with their scoring link on the admin dashboard and on the event's tasters page, without waiting for cached data to expire

### Requirement: Confirmation email
After a successful registration the system SHALL send one email to the registered address with the personal scoring link, in the signup page's language. If email is not configured or sending fails, the registration SHALL still succeed and the scoring page SHALL say that no email was sent and that the guest should bookmark the page.

#### Scenario: Email is sent
- **WHEN** Kari registers on a server with email configured
- **THEN** Kari gets one email containing the link to their personal scoring page

#### Scenario: Email cannot be sent
- **WHEN** Kari registers and the mail server cannot be reached
- **THEN** Kari is still registered and redirected to their scoring page
- **AND** the page says the email could not be sent and suggests bookmarking the page

### Requirement: Taster names are unique within an event
A registration whose name, compared case-insensitively after trimming, matches an existing taster in the event SHALL be rejected. The form SHALL be shown again asking for a different name, for example with a surname initial.

#### Scenario: Name already taken
- **WHEN** "Ola" is registered and another guest submits the name "ola" with a different email address
- **THEN** the form is shown again with a message that the name is already taken
- **AND** no taster is created

### Requirement: Email already registered
A registration with an email address that, compared case-insensitively, already belongs to a taster in the event SHALL NOT create a new taster. The system SHALL instead send that taster's existing scoring link to the address and show a page that says to check the email. It SHALL NOT show the existing scoring link or the existing taster's name.

#### Scenario: Guest lost their link
- **WHEN** Kari, who is already registered, submits the form again with the same email address
- **THEN** no new taster is created
- **AND** Kari's existing scoring link is emailed to that address
- **AND** the page says to check the email and does not contain the link

### Requirement: Signup is protected against forgery
The signup form SHALL include an anti-forgery token, and a submission without a valid token SHALL be rejected without creating a taster.

#### Scenario: Forged submission
- **WHEN** a signup POST arrives without a valid anti-forgery token
- **THEN** it is rejected and no taster is created

### Requirement: Accessible mobile signup page
The signup page SHALL follow the same layout rules as the scoring page: usable from 320 CSS px wide without horizontal scrolling or zoom, body text at least 18 CSS px, controls at least 56 CSS px high, WCAG 2.2 AA, visible labels for every field, and fully working without JavaScript. It SHALL NOT load third-party scripts.

#### Scenario: Signing up on a small phone without JavaScript
- **WHEN** a guest with JavaScript disabled opens the signup page on a 320 px wide screen and submits valid data
- **THEN** all fields and the submit button are visible without horizontal scrolling
- **AND** the guest is registered and redirected to their scoring page

### Requirement: Localized signup
All text on the signup page, its messages and the confirmation email SHALL be available in English and Norwegian, chosen in the same way as the rest of the site.

#### Scenario: Norwegian guest
- **WHEN** a guest whose browser prefers Norwegian registers
- **THEN** the signup page, its messages and the confirmation email are in Norwegian
