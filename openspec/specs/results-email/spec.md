# results-email Specification

## Purpose

Lets the admin send the results of a presented tasting to its participants by email from the dashboard, after checking the email with a test send to themselves.

## Requirements

### Requirement: Send results email to tasters
When the event is `Presented`, the admin SHALL be able to send the results email from the dashboard. It SHALL go to every taster of the event who has an email address, one email per taster, with a link to the event's results. Tasters without an email address SHALL be skipped. The email SHALL use the dashboard's language.

#### Scenario: Results sent to tasters with email
- **WHEN** the admin sends the results email for a `Presented` event with 5 tasters, of whom 4 have an email address
- **THEN** each of the 4 tasters gets one email with a link to the event's results
- **AND** the fifth taster gets no email

#### Scenario: Not presented yet
- **WHEN** the admin tries to send the results email while the event is in `Closed`
- **THEN** no email is sent and the admin is told that the results must be presented first

### Requirement: Confirm before sending results
Sending the results email SHALL require an explicit confirmation that states how many tasters will get it and names the tasters without an email address. If the results email was sent before, the confirmation SHALL also say when and to how many.

#### Scenario: First send
- **WHEN** the admin chooses "Send results email" and 4 tasters have an email address
- **THEN** the admin is asked to confirm sending to 4 tasters
- **AND** nothing is sent until the admin confirms

#### Scenario: Sending again
- **WHEN** the admin chooses "Send results email" for an event whose results were sent to 4 tasters earlier
- **THEN** the confirmation says when the results were sent and that they went to 4 tasters

### Requirement: Record of sent results
After a results send in which at least one email was sent, the event SHALL record when it was sent and how many emails were sent, and the dashboard SHALL show this.

#### Scenario: Dashboard shows the last send
- **WHEN** the admin opens the dashboard after the results email was sent to 4 tasters
- **THEN** the dashboard shows when the results were sent and that 4 emails were sent

### Requirement: Report failed results emails
After sending, the dashboard SHALL say how many results emails were sent and name the tasters whose email could not be sent.

#### Scenario: One email fails
- **WHEN** the results email to Kari cannot be sent and the other 3 are sent
- **THEN** the dashboard says that 3 emails were sent and that the email to Kari could not be sent

### Requirement: Test send to the admin
When the event is `Closed` or `Presented`, the admin SHALL be able to send the results email only to their own verified email address. A test send SHALL NOT be recorded as a results send.

#### Scenario: Admin checks the email first
- **WHEN** the admin chooses "Send test email to me"
- **THEN** only the admin gets the results email
- **AND** the dashboard's record of sent results is unchanged

### Requirement: Results email requires email configuration
When email is not configured on the server, the dashboard SHALL say that the results email cannot be sent, and a send request SHALL send nothing.

#### Scenario: No email configuration
- **WHEN** the admin opens the dashboard of a `Presented` event on a server without email configuration
- **THEN** the dashboard says that email is not configured
