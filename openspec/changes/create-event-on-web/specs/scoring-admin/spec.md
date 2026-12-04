## ADDED Requirements

### Requirement: Taster link emails name the sending admin
Every scoring link email sent by an admin action SHALL name the admin who sent it, with their name and verified email address, whether they are the event admin or a global admin. Replies to the email SHALL go to that admin's verified email address. The email SHALL still be sent from the server's configured sender address.

#### Scenario: Event admin sends links
- **WHEN** Kari Nordmann, the event admin with the verified email `kari@example.com`, sends the scoring links to all tasters
- **THEN** each email says that it was sent by Kari Nordmann (kari@example.com)
- **AND** replying to the email addresses `kari@example.com`

#### Scenario: Global admin resends one link
- **WHEN** a global admin named Alf with the verified email `alf@example.com` sends Per his scoring link
- **THEN** Per's email says that it was sent by Alf (alf@example.com)

#### Scenario: Admin without a display name
- **WHEN** the sending admin's login has no name
- **THEN** the email names the admin by their verified email address only

#### Scenario: Signup email is not from an admin
- **WHEN** a guest signs up and gets their scoring link by email
- **THEN** the email names no admin and has no admin Reply-To
