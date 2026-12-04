## ADDED Requirements

### Requirement: Dashboard links to taster editing
The dashboard SHALL NOT contain forms to edit, add or remove tasters. It SHALL show a link to the event's Tasters page for editing tasters, next to the link for editing beers. The taster links section SHALL keep the scoring link, copy, open-as, send-by-email and QR code controls for each taster.

#### Scenario: Admin wants to fix a taster's name
- **WHEN** an admin for the event opens the dashboard
- **THEN** there is an "Edit tasters" link to `/{beerTasteGuid}/tasters`, and the taster links section has no edit or remove controls

## REMOVED Requirements

### Requirement: Admin edits taster details
**Reason**: Taster editing moves from the dashboard to the table on the Tasters page, the same way as beer editing.
**Migration**: Use the edit icon on `/{beerTasteGuid}/tasters` (capability `taster-editing`, "Edit tasters on the Tasters page" and "Taster validation"). The rules (name rules and uniqueness, optional email and birth year, editable in `Setup`/`Scoring`/`Closed`) are unchanged. `POST /{guid}/admin/taster` keeps its form fields and now responds with the Tasters page.

### Requirement: Admin removes a taster
**Reason**: Taster removal moves from the dashboard to the table on the Tasters page, with the confirmation in the taster's row.
**Migration**: Use the delete icon on `/{beerTasteGuid}/tasters` (capability `taster-editing`, "Removing a taster"). Still `Setup` only, still with a confirmation. `POST /{guid}/admin/remove-taster` keeps its form fields and now responds with the Tasters page.
