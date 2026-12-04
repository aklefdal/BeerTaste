## 1. Common: admin validation

- [x] 1.1 In `BeerTaste.Common/Tasters.fs`, add `TasterAdminError = Field of TasterFieldError | NameAlreadyTaken | EmailAlreadyUsed` and the pure functions `Tasters.validateAdminEdit currentYear tasters originalName name email birthYear` (`validateDetails` + `nameTaken` against the other tasters) and `Tasters.validateAdminAdd currentYear tasters name email birthYear` (also `findByEmail` → `EmailAlreadyUsed`), both returning `Result<Taster, TasterAdminError list>` with every error collected (design Decision 3). Verify by building.
- [x] 1.2 Add xUnit tests in `BeerTaste.Tests` for both functions: valid edit and add; rename to a name taken case-insensitively; renaming to one's own name in another case is allowed; empty email and birth year allowed; invalid email and birth year; several errors collected; add with an email used by another taster (case-insensitive, trimmed). Verify with `dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj`.

## 2. Building blocks

- [x] 2.1 Rename the editable-table class `.beer-table` to `.edit-table` in `wwwroot/main.css` and `BeersView.fs`, and make the input rule also cover `input[type="email"]`. Verify by building and checking that `grep beer-table` finds nothing.
- [x] 2.2 Add the new strings `AddTaster`, `NewTaster`, `TasterAdded`, `EmailAlreadyUsed`, `EditTastersLink` (the existing `TastersLockedWhenPresented` is reused for the locked text) to the `Translations` record in `Localization.fs`, in English and Norwegian. Verify by building.

## 3. Tasters view

- [x] 3.1 In `TastersView.fs`, add `TasterInput` (raw strings), `TasterRowMode` (`Viewing | Editing | Adding | ConfirmingRemove`, design Decision 1), `tasterToInput`, `emptyInput`, an error-text function for `TasterAdminError` and the error → field mapping. Change `view` to take the `BeerTaste`, `adminForms: AdminForms option` and the mode (like `BeersView.view`). Verify by building.
- [x] 3.2 Render the rows by mode, with `taster-{index}` row ids:
  - **read-only rows:** masked email for everyone; edit icon link (`?edit={escaped name}#taster-{index}`) when `TasterEdits.canEdit`, delete icon link (`?remove=…`) when `TasterEdits.canAddOrRemove`; labels `"{EditTaster} {name}"` / `"{RemoveTaster} {name}"`;
  - **edit row:** inputs (name `maxlength` 40 `required`, email `type=email`, birth year `inputmode=numeric` `maxlength=4`) with `form="taster-form"` and `aria-label`; last cell holds `<form id="taster-form">` with anti-forgery, hidden `originalName`, save icon button, cancel icon link;
  - **errors:** `aria-invalid` on invalid inputs, `autofocus` on the first, a full-width `role="alert"` error row;
  - **confirm-remove row:** `ConfirmRemoveTaster name` across the data cells, POST form with `taster` and `confirm=yes`, cancel link;
  - **add row:** after the tasters, id `new-taster`, posting to `add-taster`.

  Below the table: the "Add taster" link (`?add=1#new-taster`) when allowed and not already adding, or the locked text for admins in `Presented`. Show the action column only when the admin can do something. Render `adminFormStyles`/`adminNotice` for admins like the Beers page. Verify by building.

## 4. Handlers and routes

- [x] 4.1 In `Program.fs`, add `renderTasters ctx tasters beerTaste notice mode` (sets `no-store` for admins) and `tasterRowMode` (reads `?edit`, `?remove`, `?add`; `Viewing` unless admin for the event, state allows it and a taster with that exact name exists). Make `tastersView` use them. Verify by building.
- [x] 4.2 Change `postAdminTaster` to use `Tasters.validateAdminEdit`; on errors render the Tasters page with 422 in `Editing(originalName, input, errors)`; map a storage `NameTaken` to `NameAlreadyTaken` the same way; on success redirect to `/{guid}/tasters?notice=tasterupdated#taster-{index}` (index from the refetched list); locked/unknown redirect to the Tasters page with the existing notice codes. Verify by building.
- [x] 4.3 Add `postAdminAddTaster` (`Setup` only, `removelocked`-style notice otherwise; `Tasters.validateAdminAdd`; 422 in `Adding` on errors; `Tasters.addTaster`, `NameTaken` → `NameAlreadyTaken`; `dc.Invalidate`; redirect with `tasteradded#taster-{index}`), the `tasteradded` code in `noticeText`, and the route `POST /{guid}/admin/add-taster`. Verify by building.
- [x] 4.4 Change `postAdminRemoveTaster`: without `confirm=yes` render the Tasters page in `ConfirmingRemove`; success and refusals redirect to the Tasters page. Verify by building.

## 5. Dashboard

- [x] 5.1 In `AdminView.fs`, remove `tasterEdit`, the `RemoveTaster` case of the confirm type and its rendering, the `.taster-edit` styles and the last column of the taster links table. Add the "Edit tasters" link (`/{guid}/tasters`) next to "Edit beers". Remove now-unused code in `Program.fs` (e.g. `fieldErrorCode`, `renderAdmin` calls for `RemoveTaster`) and unused translations (`grep`). Verify by building.
- [x] 5.2 Run `.\Format.ps1`, `dotnet build` and `dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj`, and verify that all succeed.

## 6. Browser verification (Playwright MCP, as for beers)

- [x] 6.1 Preparation: ask the user for a throwaway test event in `Setup` (created with the Console) and its GUID; start the web app in the background; `browser_navigate` to `/{guid}/tasters` and ask the user to log in as a global admin; confirm the "Admin" link in the snapshot. Touch only this event.
- [x] 6.2 Add flow in `Setup`: "Add taster" shows an empty labelled row at the bottom; add "Ola" without email and birth year; add "Kari" with email and birth year; add "Per Test". Check the rows, the masked email, and that Ola has a scoring link on the dashboard.
- [x] 6.3 Edit flow: edit Kari → inputs with full email, others read-only; change and cancel → unchanged; change the email and save → saved and masked again. Rename "Per Test" to "Per T." → row moves/updates, the URL fragment points at it.
- [x] 6.4 Validation: rename Kari to "ola" → 422, row in edit mode with "ola", name invalid, "name taken" message; birth year "3025" → year invalid; add row with empty name and email "x" → both invalid; add row with Kari's email → email invalid.
- [x] 6.5 Delete flow: delete icon of "Per T." shows the in-row confirmation; cancel keeps; confirm removes, and the old scoring link shows "link not valid".
- [x] 6.6 No JavaScript (still in `Setup`): in a `javaScriptEnabled: false` context with the session cookie, repeat one add, one edit-and-save and one delete-with-confirm.
- [x] 6.7 Visitor: in a context without cookies, `/tasters`, `?edit=Kari`, `?add=1`, `?remove=Kari` show the plain table with masked emails and no inputs or icons.
- [x] 6.8 Controls per state via the dashboard: `Scoring`/`Closed` → only edit icons, an edit with a rename still saves and keeps scores; `Presented` → no controls and the locked text, `?edit=Kari` shows the plain table. Set the event back to `Closed` afterwards.
- [x] 6.9 Dashboard: the taster links section has no edit/remove controls and the "Edit tasters" link works.
- [x] 6.10 Accessibility and layout: icon names "Edit Kari", "Remove Kari" (Norwegian "Rediger Kari", "Fjern Kari"); input labels; 375×800 screenshot; desktop screenshot of an edit row. Then stop the web app, close the browser and report the results, saying the test event can be deleted.

## 7. Docs

- [x] 7.1 Update `CLAUDE.md` and `.github/copilot-instructions.md`: Tasters page edit modes (`?edit|remove|add` by name, admins only, gated by `TasterEdits`), 422 re-render, `POST /{guid}/admin/add-taster`, `Tasters.validateAdminAdd`/`validateAdminEdit`, the dashboard no longer editing tasters, and the `.edit-table` class.
