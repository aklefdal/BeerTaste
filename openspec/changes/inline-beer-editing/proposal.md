## Why

Beer editing on the Beers page (`beer-editing`, archived 2026-12-04) works, but it looks bolted on. Each row's last cell has a `<details>` "Edit beer N" form with the fields stacked on top of each other, plus a text "Remove beer N" button. The add form is a separate section below the table, and the remove confirmation shows up at the top of the page, away from the beer. This change is the first step in freshening up the UI. Editing should happen in the table itself, where the beers are shown.

## What Changes

- **Inline edit.** An edit icon in a beer's last column switches that row to edit mode. Its cells become input fields with the current values, and the last column then shows save and cancel icons. Only one row is in edit mode at a time. The beer id stays read-only.
- **Add row.** An "Add beer" button below the table adds a new row at the bottom of the table, with empty input fields and save and cancel icons. On save, the beer gets the next free id, as today.
- **Delete icon.** A delete icon replaces the "Remove beer N" text button. The confirmation is shown in the beer's own row instead of at the top of the page. Confirming removes the beer, and cancelling returns to the normal table.
- **Icons.** Edit, delete, save, cancel and add use small inline SVG icons. Each icon button has an accessible name (`aria-label`) and a tooltip in the user's language.
- **Validation keeps the input.** If a save is invalid, the row stays in edit mode with the values that were entered and the invalid fields marked, plus the existing error messages. Today the page redirects and the input is lost.
- **Admins only, and only when the state allows.** Global admins and the event's assigned admin get the controls; nobody else does. The edit icon is shown in `Setup`, `Scoring` and `Closed`. The delete icon and the "Add beer" button are shown only in `Setup`. Other viewers, and admins in states that do not allow the action, see the plain read-only table. If they ask for edit mode (for example with a hand-made URL), they get the plain table. The server keeps checking every POST as today.
- Still works without JavaScript: edit mode, the add row and the delete confirmation are rendered by the server.
- No change to what can be edited, the validation rules, the state rules, the POST endpoints, or storage.

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `beer-editing`:
  - "Edit beers on the Beers page" becomes inline editing in the table row, shown only to admins of the event in states that allow edits.
  - "Beer edits depend on state" also says which controls are shown in each state.
  - "Adding a beer" happens in a new row at the bottom of the table.
  - "Removing a beer" uses a delete icon and asks for confirmation in the beer's row.
  - "Beer validation" keeps the entered values in the row on errors.
  - "Localized beer editing" also covers the icon tooltips.
  - New requirement: the icon buttons have accessible names in both languages.

## Impact

- **BeerTaste.Web**:
  - `templates/BeersView.fs` is rewritten around a table with read, edit, add and confirm-remove row modes.
  - The Beers page reads the edit mode from the query string (`?edit={id}`, `?add=1`, `?remove={id}`). It ignores it for non-admins and for actions the state does not allow.
  - `postAdminBeer` and `postAdminAddBeer` render the page with the row still in edit mode when validation fails, instead of redirecting. Successful saves still redirect (PRG) to the beer's row.
  - New CSS for the editable table and the icon buttons in `wwwroot/main.css`.
  - New `Localization.fs` strings (icon labels, cancel and add texts) in English and Norwegian.
- **BeerTaste.Common**: no change.
- **Storage, routes for POSTs, Console**: no change.
- **Docs**: `CLAUDE.md` and `.github/copilot-instructions.md` describe the Beers page edit modes.
