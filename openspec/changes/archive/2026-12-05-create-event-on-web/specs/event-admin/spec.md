## MODIFIED Requirements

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
