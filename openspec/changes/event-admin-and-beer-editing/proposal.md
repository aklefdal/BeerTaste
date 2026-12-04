## Why

Beers and the event's details (description, date) can only be changed today by editing the Excel workbook and pushing it with the Console. That push is also the only place an event is created. This is the next step towards the web-only tasting in `PLAN.md`. Right now only the people listed in `BeerTaste:AdminEmails` (app settings) can run an event. A host who is not one of them cannot run their own tasting without a redeploy or a settings change.

This proposal assumes the change `taster-signup` is implemented and archived. It builds on its taster editing, `TasterEdits` state rules and `AdminConfirm` confirmation steps. It will be updated after `taster-signup` is archived.

## What Changes

- **Event admin.** Each event can have one assigned admin, stored as an email address on the event. A user is admin for an event when their verified login email matches either `BeerTaste:AdminEmails` (a *global admin*, as today, admin for every event) or the event's assigned admin email (an *event admin*, admin for that event only). Emails are compared trimmed and case-insensitively. Users without a verified email are never admin.
- An event admin has the full admin dashboard for their event: lifecycle, scores, taster links and emails, signup QR, taster edits, plus the new editing below. They see the event's results in every state and get the "Admin" link on that event's pages. They have no admin rights on other events.
- Only a global admin can assign, change or clear the event admin. The event admin sees who is assigned but cannot change it.
- **Editable event Home page (`/{guid}`).** For admins of the event, the Home page shows an edit form for the description and the date, and for global admins also the event admin email. Saving updates the event at once, without waiting for cached data to expire. The short name (the event's storage key, used by the Console) stays read-only.
- **Beer editing on the Beers page (`/{guid}/beers`).** For admins of the event:
  - edit a beer's name, type, origin, producer, ABV, volume, price and packaging in `Setup`, `Scoring` and `Closed`, not in `Presented`;
  - add a beer (gets the next free id) and remove a beer (after a confirmation) only in `Setup`.

  Beer ids never change, so scores stay attached to their beer. Decimal input accepts both comma and period.
- Admin authorization (`requireAdmin`, the page context's `IsAdmin`, results visibility) becomes per event instead of global.
- The Console is unchanged. Its Beers push in `Setup` still replaces all beers, including beers added or edited on the web. This is a known risk, as with tasters in `taster-signup`.

## Capabilities

### New Capabilities
- `event-admin`: assigning the single event admin and deciding who is admin for an event (global admins or the assigned event admin), including what an event admin may and may not do.
- `event-details-editing`: admins of an event edit its description and date on the event Home page; global admins also edit the event admin email there.
- `beer-editing`: admins of an event edit, add and remove beers on the Beers page, with validation and state rules.

### Modified Capabilities
- `scoring-admin`: "Admin authorization" and "Admin link on event pages" become per event: a configured admin or the event's assigned admin.
- `results-visibility`: "Admins always see results" includes the event's assigned admin.
- `tasting-lifecycle`: "Beers and tasters are frozen after Setup" (the version from `taster-signup`) is narrowed. Beers may be added or removed on the web only in `Setup`, and their details may be edited in `Scoring` and `Closed`.

## Impact

- **BeerTaste.Common**:
  - `BeerTaste.fs`: new optional `AdminEmail` on the `BeerTaste` record and entity, plus merge updates for description/date and for the admin email.
  - New pure authorization functions, `EventAdmins.isAdminFor` and `canAssignAdmin`.
  - `Beers.fs`: beer validation (`validateBeer`, decimal parsing), `nextBeerId`, and single-beer `addBeer`, `updateBeer` and `removeBeer`.
  - `ScoringState.fs`: `BeerEdits.canEdit` and `canAddOrRemove`.
  - Unit tests for all of the above.
- **BeerTaste.Web**:
  - `pageContext` takes the event into account.
  - `requireAdmin` and `requireResultsVisible` check per event.
  - New admin POSTs `/{guid}/admin/event`, `/{guid}/admin/beer`, `/{guid}/admin/add-beer` and `/{guid}/admin/remove-beer`.
  - Edit forms in `BeerTasteView.fs` and `BeersView.fs`, and new `Localization.fs` strings in English and Norwegian.
- **Storage**: no new tables. One new optional property `AdminEmail` on `beertaste` rows. Existing events have none, so only global admins can run them, as today.
- **Docs**: `CLAUDE.md` and `.github/copilot-instructions.md` describe event admins, the new routes and the Console Beers-push risk.
- **Console**: no code change.
