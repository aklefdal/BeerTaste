## 1. Building blocks

- [x] 1.1 Create `BeerTaste.Web/templates/Icons.fs` with inline SVG icons `edit`, `delete`, `save`, `cancel` and `add` (`aria-hidden`, `focusable="false"`, `currentColor`), and add it to the `.fsproj` before `BeersView.fs`. Add helpers `iconLink href label icon` and `iconButton label icon` that set `aria-label` and `title`. Verify by building.
- [x] 1.2 Add the new strings `CancelEdit` and `NewBeer` to the `Translations` record in `Localization.fs`, in English and Norwegian. Verify by building.
- [x] 1.3 Add the editable-table CSS to `wwwroot/main.css`:
  - `.table-scroll`, `.beer-table`, `tr.editing`, `td.actions`;
  - `.icon-button` with hover and `:focus-visible`, and `.icon-button.danger`;
  - inputs that fill their cell, a minimum width for inputs, right-aligned numeric inputs, `input[aria-invalid=true]`;
  - the error row.

  Verify by building.

## 2. Beers view

- [x] 2.1 Add the `BeerRowMode` DU (`Viewing | Editing | Adding | ConfirmingRemove`, design Decision 1) to `BeersView.fs`, plus a pure function from a stored `Beer` to `BeerInput` (invariant-culture numbers). Change `view` to take a `BeerRowMode` instead of `confirmRemove: int option`. Verify by building.
- [x] 2.2 Render the rows by mode:
  - **read-only rows:** in the last column, an edit icon link (`?edit={id}#beer-{id}`) when `BeerEdits.canEdit`, and a delete icon link (`?remove={id}#beer-{id}`) when `BeerEdits.canAddOrRemove`;
  - **edit row:** the id as text, inputs with `form="beer-form"` and `aria-label`, and in the last cell the `<form id="beer-form">` with the anti-forgery token, the hidden `beerId`, a save icon button and a cancel icon link;
  - **error row:** for `BeerFieldError`s, the invalid inputs get `aria-invalid` and the first one gets `autofocus`; a full-width error row with `role="alert"` lists the messages;
  - **confirm-remove row:** the `ConfirmRemoveBeer` text across the data cells, a POST form with `confirm=yes` and a cancel link;
  - **add row:** after the beers, an add row with the id cell showing `NewBeer`, posting to `add-beer`.

  Below the table, show an "Add beer" link (`?add=1#new-beer`) with the add icon when `BeerEdits.canAddOrRemove` and not already adding. Show the action column only when the admin can edit or add/remove. Verify by building.
- [x] 2.3 Remove the old `<details>` edit forms, the separate add section and the top-of-page confirm box from `BeersView.fs`. Drop the `.admin-edit` rules from `Layout.adminFormStyles` if nothing else uses them (`grep`). Keep the `BeersLockedWhenPresented` text for admins in `Presented`. Verify by building.

## 3. Handlers

- [x] 3.1 In `Program.fs`, make `beersView` resolve the mode from `?edit`, `?remove` and `?add`, in that order. Fall back to `Viewing` unless the viewer is admin for the event, the state allows the action and the beer exists. Change `renderBeers` to take the mode. Verify by building.
- [x] 3.2 Change `postAdminBeer` and `postAdminAddBeer`:
  - on validation errors, render the Beers page with status 422 in mode `Editing` / `Adding`, with the submitted `BeerInput` and errors, instead of redirecting;
  - on success, redirect to `?notice=beerupdated#beer-{id}` / `?notice=beeradded#beer-{id}`.

  Change `postAdminRemoveBeer` without `confirm=yes` to render mode `ConfirmingRemove`. Verify by building.
- [x] 3.3 Run `.\Format.ps1`, `dotnet build` and `dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj`, and verify that all of them succeed.

## 4. Browser verification (Playwright MCP, design Decision 8)

- [x] 4.1 Preparation:
  - ask the user to create a throwaway test event in `Setup` with the Console, and get its GUID;
  - start the web app in the background (`dotnet run --project BeerTaste.Web/BeerTaste.Web.fsproj`);
  - `browser_navigate` to `http://localhost:5000/{guid}/beers` and ask the user to log in as a global admin in that browser window;
  - with `browser_snapshot`, confirm that the "Admin" link is shown.

  Touch only this event.
- [x] 4.2 Add flow in `Setup`:
  - click "Add beer" and check that the snapshot shows a new row with empty labelled inputs after the last beer;
  - fill in name, ABV "6,5", volume "0,33" and price, then save. Check that the row shows id 1 (or the next id), 6.5 % and 0.33 l;
  - add two more beers.
- [x] 4.3 Edit flow:
  - click the edit icon of beer 2: the row shows inputs with the current values and the id as text, and the other rows stay read-only;
  - change the name and cancel: the old name is shown;
  - edit again, change the price and save: the new price is shown.
- [x] 4.4 Validation:
  - edit beer 2 with name "Test name" and ABV "abc", then save: the snapshot shows the row still in edit mode with "Test name" and "abc", ABV marked invalid, and the error row;
  - in the add row, an empty name keeps the row with the name marked invalid.
- [x] 4.5 Delete flow:
  - the delete icon of beer 3 shows the confirmation in that row; cancel keeps the beer;
  - delete again and confirm: beer 3 is gone, and the others keep their ids.
- [x] 4.6 No JavaScript, still in `Setup`. The lifecycle cannot return to `Setup`, so this must come before 4.8. With `browser_run_code_unsafe`, open a context with `javaScriptEnabled: false` and the session cookie copied from the main context. Repeat one add, one edit-and-save and one delete-with-confirm there.
- [x] 4.7 Visitor: with `browser_run_code_unsafe`, open a new context without cookies and check that `/{guid}/beers`, `?edit=1`, `?add=1` and `?remove=1` show the plain table with no inputs and no icons.
- [x] 4.8 Controls per state, via the dashboard state buttons:
  - `Scoring` and `Closed`: only edit icons, no delete icons, no "Add beer", and `?add=1` / `?remove=1` show the plain table. An edit still saves;
  - `Presented`: no controls, the locked message is shown, and `?edit=1` shows the plain table.

  Set the event back to `Closed` afterwards.
- [x] 4.9 Accessibility and layout:
  - in the snapshot, the icon controls are named "Edit beer 2", "Remove beer 2" and so on;
  - after switching the language to Norwegian, they read "Rediger øl 2" and so on;
  - `browser_resize` to 375×800 and `browser_take_screenshot`: the table scrolls horizontally, and the icons stay usable;
  - take a desktop screenshot of the edit row for the user to judge the look.
- [x] 4.10 Stop the web app and close the browser. Report the results to the user, with the screenshots, and say that the test event can be deleted.

## 5. Docs

- [x] 5.1 Update `CLAUDE.md` and `.github/copilot-instructions.md`:
  - the Beers page edit modes (`?edit|remove|add`, admins only and gated by state);
  - validation errors re-render with 422;
  - `Icons.fs`.
