## MODIFIED Requirements

### Requirement: Distributing taster links
For each taster with a scoring link, the Tasters page (`/{beerTasteGuid}/tasters`) SHALL offer admins of the event a copy icon that copies the taster's personal scoring link to the clipboard, and a QR code icon that opens a large QR code of that link. The scoring link itself SHALL NOT be shown as text. The large QR code page SHALL show the taster's name and a QR code large enough to be scanned by a phone from a laptop screen, SHALL be shown only to admins of the event, and SHALL NOT be stored by the browser or shared caches. Taster links and their QR codes SHALL be shown only to admins of the event, in every state of the event. The dashboard SHALL NOT show taster links.

#### Scenario: Taster scans QR code
- **WHEN** Per has lost their link, the admin clicks the QR code icon of Per on the Tasters page and Per scans the QR code on the admin's screen
- **THEN** Per's phone opens Per's own scoring page

#### Scenario: Admin copies a link
- **WHEN** an admin for the event clicks the copy icon of Kari on the Tasters page
- **THEN** Kari's scoring link is on the clipboard, the icon briefly confirms the copy, and the link is not shown on the page

#### Scenario: Visitor sees no links
- **WHEN** a viewer who is not admin for the event opens `/{beerTasteGuid}/tasters`
- **THEN** the page contains no scoring links, copy icons or QR code icons

#### Scenario: Large QR code for non-admins
- **WHEN** a viewer who is not an admin for the event opens the large QR code page of a taster
- **THEN** it is refused in the same way as other admin pages

#### Scenario: Unknown taster
- **WHEN** an admin for the event opens the large QR code page for a name that is not a taster of the event
- **THEN** a "not found" page is shown

#### Scenario: Taster without a link
- **WHEN** a taster has no scoring token
- **THEN** the Tasters page shows no copy or QR code icon for that taster

### Requirement: Emailing taster links
When email is configured, the admin SHALL be able to email tasters their personal scoring link from the Tasters page: to one taster with an email icon in the taster's row, or, after an explicit confirmation, to all tasters with an email address with a "Send links by email to all tasters" button. This SHALL only be possible in `Setup` or `Scoring`. The email SHALL use the admin's language, and the Tasters page SHALL report emails that could not be sent. The email icon SHALL only be shown for tasters with an email address. When email is not configured, the Tasters page SHALL tell admins that links cannot be emailed.

#### Scenario: Send links to all tasters
- **WHEN** the admin chooses "Send links by email to all tasters" on the Tasters page for an event with 4 tasters, where Per has no email address
- **THEN** the admin is asked on the Tasters page to confirm sending to 3 tasters and told that Per has no email address
- **AND** nothing is sent until the admin confirms
- **AND** after confirming, each of the 3 tasters gets an email with their own scoring link, and the Tasters page reports how many were sent

#### Scenario: Resend to one taster
- **WHEN** the admin clicks the email icon of Kari on the Tasters page
- **THEN** only Kari gets an email with their scoring link, and the Tasters page is shown again at Kari's row with a notice that it was sent

#### Scenario: Taster without email address
- **WHEN** Per has no email address
- **THEN** the row of Per has no email icon

#### Scenario: Sending fails
- **WHEN** the mail server cannot be reached while sending to Kari
- **THEN** the Tasters page says that the email to Kari could not be sent

#### Scenario: Scoring finished
- **WHEN** the event is `Closed`
- **THEN** the Tasters page offers no way to email links, and a send request is refused

#### Scenario: Results presented
- **WHEN** the event is `Presented`
- **THEN** the Tasters page offers no way to email links, and a send request is refused

### Requirement: Dashboard links to taster editing
The dashboard SHALL NOT contain forms to edit, add or remove tasters, and SHALL NOT contain a taster links section. It SHALL show a link to the event's Tasters page, next to the link for editing beers, whose text says that tasters and their links are found there.

#### Scenario: Admin wants to fix a taster's name
- **WHEN** an admin for the event opens the dashboard
- **THEN** there is a link to `/{beerTasteGuid}/tasters` for tasters and their links, and the dashboard shows no taster links, edit or remove controls

## REMOVED Requirements

### Requirement: Open as taster
**Reason**: The admin does not need to enter scores through a taster's scoring page; scores can be corrected in the dashboard's score matrix, and a taster who needs help can scan the large QR code.
**Migration**: Correct scores in the score matrix on `/{beerTasteGuid}/admin`. To open a taster's scoring page anyway, copy the link with the copy icon on the Tasters page and paste it in a browser.
