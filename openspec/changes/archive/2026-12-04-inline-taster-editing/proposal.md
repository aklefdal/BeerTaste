## Why

Beers are now edited in the table on the Beers page (`inline-beer-editing`, archived 2026-12-04), but tasters are still edited on the admin dashboard: each row of the "Taster links" table has an "Edit {name}" `<details>` form with stacked fields and a text "Remove {name}" button, and the remove confirmation shows up at the top of the section. The two lists should work the same way, and the dashboard should go back to being about running the tasting (state, scores, links), not about maintaining the list of tasters. Admins also have no way to add a taster themselves: a guest without a phone, or a taster the admin wants to register on someone's behalf, has to go through the public signup page.

## What Changes

- **Inline edit on the Tasters page.** For admins of the event, an edit icon in a taster's last column switches that row to edit mode: the name, email and birth year cells become input fields with the current values, and the last column shows save and cancel icons. One row at a time. The rules are the existing admin rules (`Tasters.validateDetails`: name required and unique, email and birth year optional but valid). A rename keeps the token and the scores, as today.
- **Add row (new).** In `Setup`, an "Add taster" link below the table adds a new row at the bottom with empty inputs. The name is required and unique; email and birth year are optional (admin rules, not the stricter signup rules). An email address already used by another taster in the event is refused. The new taster gets a new scoring token. No email is sent; the admin can send the link from the dashboard.
- **Delete icon.** In `Setup`, a delete icon replaces the "Remove {name}" button. The confirmation is shown in the taster's own row.
- **Validation keeps the input.** An invalid save re-renders the Tasters page (status 422) with the row still in edit mode, the entered values, the invalid fields marked and the messages below the row. "Name already taken" is shown the same way, on the name field.
- **Admins only, and only when the state allows.** Edit icon in `Setup`, `Scoring` and `Closed` (`TasterEdits.canEdit`); delete icon and "Add taster" only in `Setup` (`TasterEdits.canAddOrRemove`). Others see the plain read-only table, also with a hand-made `?edit=` URL.
- **Emails stay masked in read-only rows**, for everyone (the page may be shown on a projector). Only the edit row shows the full address, in its input.
- **BREAKING (UI): the dashboard no longer edits or removes tasters.** The edit forms and the remove button and confirmation are removed from the "Taster links" section. The section keeps the links, copy, open-as, send-by-email and QR codes, and gets an "Edit tasters" link to the Tasters page (like "Edit beers"). The `POST /{guid}/admin/taster` and `/remove-taster` endpoints stay, but now redirect to and render the Tasters page.
- Works without JavaScript, reuses the `Icons.fs` icons and the editable-table CSS from the Beers page.

## Capabilities

### New Capabilities
- `taster-editing`: editing, adding and removing tasters in the table on the Tasters page — row modes, state gating, validation with kept input, accessible icon controls, localization.

### Modified Capabilities
- `scoring-admin`: "Admin edits taster details" and "Admin removes a taster" are removed from the dashboard (moved to `taster-editing`); the dashboard links to the Tasters page for editing.
- `tasting-lifecycle`: "Beers and tasters are frozen after Setup" now allows tasters to be added by signup **or by the admin** in `Setup`.
- `event-admin`: the event admin's full set of actions includes adding tasters, and taster editing happens on the Tasters page.

## Impact

- **BeerTaste.Web**:
  - `templates/TastersView.fs` is rewritten around a table with read, edit, add and confirm-remove row modes (mirroring `BeersView.fs`).
  - `templates/AdminView.fs`: `tasterEdit`, the `RemoveTaster` confirm case and the `.taster-edit` styles are removed; an "Edit tasters" link is added.
  - `Program.fs`: `tastersView` resolves the row mode from `?edit|remove|add`; `postAdminTaster` and `postAdminRemoveTaster` render/redirect to the Tasters page; new `postAdminAddTaster` and route `POST /{guid}/admin/add-taster`.
  - `Localization.fs`: new strings (add taster, new taster, taster added, email already used, edit tasters link) in English and Norwegian.
  - `wwwroot/main.css`: the editable-table classes are generalised if needed (`.beer-table` → shared class).
- **BeerTaste.Common**: a pure helper for the admin add (validate with `validateDetails`, check name and email uniqueness); `Tasters.addTaster` is reused as is.
- **Storage, Console**: no change.
- **Docs**: `CLAUDE.md` and `.github/copilot-instructions.md` describe the Tasters page edit modes, the new endpoint and the slimmer dashboard.
