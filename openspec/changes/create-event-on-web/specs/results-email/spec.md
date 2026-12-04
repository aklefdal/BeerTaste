## ADDED Requirements

### Requirement: Results email names the sending admin
Every results email sent to tasters SHALL name the admin who sent it, with their name and verified email address, whether they are the event admin or a global admin. Replies to the email SHALL go to that admin's verified email address. The email SHALL still be sent from the server's configured sender address. The test email to the admin SHALL use the same text, naming the admin themselves.

#### Scenario: Event admin sends the results
- **WHEN** Kari Nordmann, the event admin with the verified email `kari@example.com`, sends the results email
- **THEN** each taster's email says that it was sent by Kari Nordmann (kari@example.com)
- **AND** replying to the email addresses `kari@example.com`

#### Scenario: Global admin sends the results
- **WHEN** a global admin named Alf with the verified email `alf@example.com` sends the results email for an event that has another assigned admin
- **THEN** each taster's email says that it was sent by Alf (alf@example.com)

#### Scenario: Test email looks like the real one
- **WHEN** Kari sends the test email to herself
- **THEN** the test email says that it was sent by Kari Nordmann (kari@example.com)
