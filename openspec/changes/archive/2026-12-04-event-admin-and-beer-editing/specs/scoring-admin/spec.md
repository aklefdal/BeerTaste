# Spec Delta

## MODIFIED Requirements

### Requirement: Admin authorization
A user SHALL be an admin of an event only when logged in with a verified email address that is in the configured admin list or equals the event's assigned admin email. The event GUID or short name SHALL NOT grant admin access. Every admin page and admin action SHALL check this on the server, for the event the request is about.

#### Scenario: Configured admin
- **WHEN** a user logged in with a verified email that is in the admin list opens `/{beerTasteGuid}/admin`
- **THEN** the admin dashboard is shown

#### Scenario: Assigned event admin
- **WHEN** a user logged in with a verified email equal to the event's assigned admin email opens `/{beerTasteGuid}/admin`
- **THEN** the admin dashboard is shown

#### Scenario: Not logged in
- **WHEN** a user who is not logged in opens `/{beerTasteGuid}/admin`
- **THEN** the dashboard is not shown and the user is asked to log in

#### Scenario: Logged in but not admin
- **WHEN** a logged-in user whose email is neither in the admin list nor the event's assigned admin email opens `/{beerTasteGuid}/admin` or posts an admin action
- **THEN** the request is refused with status 403 and nothing is changed

#### Scenario: Unverified email
- **WHEN** a user is logged in with an email in the admin list, or equal to the event's admin email, that the identity provider reports as not verified
- **THEN** the user is not treated as admin

### Requirement: Admin link on event pages
When the viewer is admin for the event, every page of that event (the event page and its beers, tasters, scores and results pages) SHALL show a navigation link to the event's admin dashboard. Viewers who are not admin for that event SHALL NOT see the link.

#### Scenario: Admin browses the results
- **WHEN** an admin for the event opens `/{beerTasteGuid}/results`
- **THEN** the navigation contains a link to `/{beerTasteGuid}/admin`

#### Scenario: Taster browses the beers
- **WHEN** a viewer who is not logged in, or is logged in but not admin for the event, opens `/{beerTasteGuid}/beers`
- **THEN** the page has no link to `/{beerTasteGuid}/admin`

#### Scenario: Event admin on another event's pages
- **WHEN** the assigned admin of one event opens the beers page of another event they are not admin for
- **THEN** the page has no link to that event's admin dashboard
