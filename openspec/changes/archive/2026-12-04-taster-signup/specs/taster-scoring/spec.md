# Spec Delta

## ADDED Requirements

### Requirement: Tokens survive admin edits
When the admin changes a taster's name, email address or birth year, the taster SHALL keep their scoring token, and their scoring page SHALL greet them by the new name and show the scores they have entered.

#### Scenario: Renamed taster keeps their link
- **WHEN** the admin renames "Beerlover69" to "Per H." after they have scored 3 beers
- **THEN** their existing scoring link still works
- **AND** the page greets them as "Per H." and shows their 3 scores

### Requirement: Registration confirmation on the scoring page
Right after a signup, the scoring page SHALL say that the taster is registered and, unless the confirmation email failed or was not sent, that the link has also been sent by email. If no email was sent, it SHALL say so and suggest bookmarking the page. The confirmation SHALL NOT show the taster's email address.

#### Scenario: Just registered
- **WHEN** Kari is redirected to their scoring page after signing up and the email was sent
- **THEN** the page says Kari is registered and that the link was sent by email
- **AND** it says that scoring has not started yet

#### Scenario: Opening the link later
- **WHEN** Kari opens their scoring link from the email later
- **THEN** the page shows no registration confirmation
