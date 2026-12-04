# Tasks

## 0. Prerequisite

- [ ] 0.1 Confirm `taster-signup` is archived. Update this change's design and the `tasting-lifecycle` delta to the final names and texts (`TasterEdits`, `AdminConfirm`, `Tasters.validateEmail`, `noticeText`, "Beers and tasters are frozen after Setup"). Verify with `openspec validate event-admin-and-beer-editing`.

## 1. Common: event admin

- [ ] 1.1 Add `AdminEmail: string option` to the `BeerTaste` record.
  - `beertasteToEntity` writes it only when it is `Some`.
  - `entityToBeerTaste` reads a missing or empty value as `None`.
  - `addBeerTaste` sets `None`.

  Fix the call sites that build the record and verify in `ScoringStateTests` (or a new `BeerTasteTests`) that the entity round-trips with and without an admin email.
- [ ] 1.2 Add merge updates to `BeerTaste.fs`: `BeerTasteStorage.setAdminEmail` (`None` written as `""`) and `BeerTasteStorage.updateDetails`, which sets `Description` and `Date`. Verify by building.
- [ ] 1.3 Add pure `BeerTasteStorage.validateDetails description dateText` (description ≤ 200 characters, date `yyyy-MM-dd`) with an error DU. Verify with unit tests: an empty description is allowed, 200 and 201 characters, `2026-13-40`, an empty date.
- [ ] 1.4 Create `BeerTaste.Common/EventAdmins.fs` with the `AdminRole` DU (`GlobalAdmin | EventAdmin`), `EventAdmins.roleFor globalAdmins eventAdminEmail user` and `canAssignAdmin`, and add it to the `.fsproj` after `Users.fs` and `BeerTaste.fs`. Verify with new `EventAdminsTests`:
  - a global admin wins over an event admin;
  - the event email matches across case and whitespace;
  - an unverified user (`Email = None`) gets no role;
  - an empty assignment gives no role;
  - another event's admin gets no role;
  - only `GlobalAdmin` can assign.

## 2. Common: beers

- [ ] 2.1 Add `BeerEdits.canEdit` (Setup/Scoring/Closed) and `BeerEdits.canAddOrRemove` (Setup) to `ScoringState.fs` and verify every state in `ScoringStateTests`.
- [ ] 2.2 Add `Beers.parseDecimal` (comma or period, invariant culture), the `BeerInput` record, the `BeerFieldError` DU, `Beers.validateBeer id input` (collects every error, with the limits from design Decision 5) and `Beers.nextBeerId`. Verify with a new `BeersTests`:
  - `"6,5"` and `"6.5"`;
  - an empty or 101-character name;
  - ABV -1, 0, 100 and 101;
  - volume 0 and 0.33;
  - a negative price;
  - `nextBeerId` of `[]` and of `[1; 2; 8]`.
- [ ] 2.3 Add `Beers.addBeer` (`AddEntity`, which surfaces a 409), `Beers.updateBeer` (`UpdateEntity` Replace with `ETag.All`, which surfaces a 404) and `Beers.removeBeer` (`DeleteEntity`). Verify by building and with a unit test that the entity for a beer with empty optional strings round-trips through `entityToBeer`.
- [ ] 2.4 Run `dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj` and verify that all tests pass.

## 3. Web: per-event authorization

- [ ] 3.1 Change `Layout.PageContext` to carry `AdminRole: AdminRole option` and add an `isAdmin page` helper. Change `Program.pageContext` to `pageContext ctx (beerTaste: BeerTaste option)` using `EventAdmins.roleFor`. Update every handler: event pages pass `dc.FetchBeerTaste guid`, the homepage passes `None`. Verify by building.
- [ ] 3.2 Change `requireAdmin` to fetch the event from storage after the login check (unknown → 404) and to pass `User`, `AdminRole` and `BeerTaste` to the handler (no role → 403). Simplify `adminPost` and all admin handlers so they use the event they are given. Verify manually:
  - a global admin can open any dashboard;
  - an assigned event admin can open only their own event's dashboard and gets 403 on another event;
  - a not-logged-in user gets 401.
- [ ] 3.3 Make `requireResultsVisible` use the per-event role. Verify manually that the event admin sees results in `Closed` on their own event and gets the 403 "not available yet" page on another `Closed` event.
- [ ] 3.4 Verify manually that the top navigation shows "Admin" on an event's pages only to that event's admins.

## 4. Web: editable Home page

- [ ] 4.1 Add English and Norwegian strings to `Localization.fs`:
  - edit labels and Save;
  - the event admin label and the read-only text;
  - notices `eventupdated`, `invaliddate`, `descriptiontoolong`, `invalidemail` and `adminlocked`.

  Verify that it builds.
- [ ] 4.2 Extend `BeerTasteView.view` with an `adminForms` option (anti-forgery, role, notice). It renders a no-JS form for the description and date, plus the admin email input for global admins only, or the assigned email read-only for the event admin. Visitors get today's markup. Set `Cache-Control: no-store` when forms are rendered. Verify by building, and that the page source as a visitor contains no form and no admin email.
- [ ] 4.3 Add `POST /{guid}/admin/event`:
  - anti-forgery and per-event admin check via `adminPost`;
  - `validateDetails` and `Tasters.validateEmail` for a non-empty admin email;
  - refuse an `adminEmail` change unless `canAssignAdmin`;
  - `updateDetails`, then `setAdminEmail` when it changed;
  - `dc.Invalidate`, then a 303 to `/{guid}?notice=…`.

  Verify manually:
  - a global admin changes the description and date and assigns an event admin;
  - the event admin can edit the description but a forged `adminEmail` post is refused;
  - after clearing the assignment, the former event admin gets 403 on the next request;
  - an invalid date or email changes nothing.

## 5. Web: beer editing

- [ ] 5.1 Add English and Norwegian strings:
  - the beer form labels;
  - Edit, Add beer, Remove and the confirmation text naming the beer;
  - the field error messages;
  - notices `beerupdated`, `beeradded`, `beerremoved`, `beerslocked`, `beeraddremovelocked` and `unknownbeer`.

  Verify that it builds.
- [ ] 5.2 Extend `BeersView.view` with an `adminForms` option. It renders a `<details>` edit form per beer when `BeerEdits.canEdit`, and an add form plus a remove button per beer when `BeerEdits.canAddOrRemove`. A `confirmRemove: int option` renders the confirmation box. Visitors get today's markup. Verify by building.
- [ ] 5.3 Add `POST /{guid}/admin/beer` (state check, `validateBeer` with the posted id, `updateBeer`, 404 → `unknownbeer`), `POST /{guid}/admin/add-beer` (Setup only, `nextBeerId`, `addBeer`, one retry on 409) and `POST /{guid}/admin/remove-beer` (Setup only; without `confirm=yes` re-render the Beers page with the confirmation; with it `removeBeer`). Each calls `dc.Invalidate` and redirects with 303 to `/{guid}/beers?notice=…`. Register the routes. Verify manually:
  - edit a price with a decimal comma in `Scoring`, and the results and dashboard show the new values;
  - add a beer in `Setup` and it gets the next id;
  - removal asks for confirmation and leaves the other ids unchanged;
  - edit in `Presented`, and add or remove in `Scoring`, are refused with nothing changed;
  - a non-admin POST gets 403.
- [ ] 5.4 Add links from the admin dashboard to the editable Home and Beers pages, and verify them manually.

## 6. Docs and finish

- [ ] 6.1 Update `CLAUDE.md` and `.github/copilot-instructions.md`:
  - global admins and event admins (`AdminEmail` on the event row, `EventAdmins.roleFor`, per-event `PageContext.AdminRole`);
  - the new routes;
  - the beer and event-details functions;
  - `BeerEdits`;
  - the warning that a Console Beers push in `Setup` replaces web-edited beers.

  Verify that the two files agree.
- [ ] 6.2 Run `.\Format.ps1`, then `.\Check-Format.ps1`, `dotnet build` and `dotnet test`, and verify that they all pass.
