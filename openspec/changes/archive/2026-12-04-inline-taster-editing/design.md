## Context

Builds on `inline-beer-editing` (archived 2026-12-04), which gave the Beers page server-rendered row modes, `templates/Icons.fs` and the editable-table CSS in `wwwroot/main.css`, and on `taster-signup` / `event-admin-and-beer-editing`, which added the admin taster endpoints.

**Tasters today**
- `templates/TastersView.fs`: `view beerTasteGuid language page tasters` renders a read-only table (name, masked email, birth year) for everyone. No admin controls.
- `templates/AdminView.fs`, section "Taster links": per taster a row with the scoring link, copy, open-as, send-by-email, QR code, and a last cell with `tasterEdit` (a `<details>` "Edit {name}" form with stacked labelled inputs, `TasterEdits.canEdit`) and a "Remove {name}" button (`TasterEdits.canAddOrRemove`). A remove without `confirm=yes` re-renders the dashboard with an `admin-confirm` box at the top of the section (`AdminView.RemoveTaster name`).
- `Program.fs`: `postAdminTaster` (form `originalName, name, email, birthYear`) validates with `Tasters.validateDetails`, checks `Tasters.nameTaken` against the other tasters and calls `TasterUpdates.updateTaster` (rename moves scores, keeps the token). Every outcome redirects to `/{guid}/admin?notice=…#taster-links`; validation errors only report the first error code, and the input is lost. `postAdminRemoveTaster` (form `taster, confirm`) calls `Tasters.removeTaster`.
- Tasters are identified by name (the RowKey); there is no numeric id. Names are at most 40 chars, without `| / \ # ?` or control characters.
- Admins can not add tasters; `Tasters.addTaster` (new token, `NameTaken` on 409) is only used by signup.

## Goals / Non-Goals

**Goals:**
- Edit, add and remove tasters in the table on the Tasters page, with the same look, row modes and no-JS behaviour as the Beers page.
- Show controls only to admins of the event, and only for actions the state allows (`TasterEdits`).
- Keep the entered values and mark the invalid fields on errors, including "name already taken".
- Let admins add a taster in `Setup`.
- Take taster editing off the dashboard, leaving it focused on links, scores and state.

**Non-Goals:**
- Changing the name, email or birth-year rules, the rename semantics (scores and token follow) or the state rules.
- Sending an email when the admin adds a taster (the dashboard already sends links).
- Showing unmasked emails in read-only rows, or emails to non-admins.
- Moving the scoring links, QR codes or send buttons off the dashboard.
- A shared generic "editable table" component for beers and tasters. The two views stay separate; they share icons and CSS only.

## Decisions

### 1. Row modes keyed by taster name
```fsharp
type TasterInput = { Name: string; Email: string; BirthYear: string }   // raw form strings

type TasterRowMode =
    | Viewing
    | Editing of originalName: string * input: TasterInput * errors: TasterAdminError list
    | Adding of input: TasterInput * errors: TasterAdminError list
    | ConfirmingRemove of name: string
```
(`TasterAdminError` is defined in Common, see Decision 3.)
`GET /{guid}/tasters` reads `?edit={name}`, `?remove={name}` or `?add=1` (that order), URL-encoded. Like `beerRowMode`, a `tasterRowMode` in `Program.fs` returns `Viewing` unless the viewer is admin for the event, the state allows the action (`TasterEdits.canEdit` / `canAddOrRemove`) and a taster with exactly that name exists.

Element ids use the taster's position, not the name: `taster-{index}` (index in the rendered list), and `new-taster` for the add row. Names may contain spaces, quotes and non-ASCII letters, which are poor `id`/fragment values; the index is always valid. Links are `?edit={Uri.EscapeDataString name}#taster-{index}`.
- *Alternative:* add a numeric id to tasters. Rejected: a storage change for a UI concern, and the Console and scores key on the name.
- *Alternative:* use the token as row key in URLs. Rejected: tokens are secrets and must not appear in URLs, history or logs outside `/score/`.

`TasterInput` and the mode live in `TastersView.fs` (like `BeerRowMode` in `BeersView.fs`); `TasterInput` is a view type, since Common's validation already takes three strings.

### 2. Same markup pattern as the Beers page
One `<form id="taster-form" method="post">` in the last cell of the edit or add row (anti-forgery token, hidden `originalName` for edits, save icon button), inputs in the other cells with `form="taster-form"` and `aria-label` = the column name. The confirm-remove row spans the data cells with `ConfirmRemoveTaster name` and has its own small form (`taster`, `confirm=yes`). Cancel is a link to `/{guid}/tasters#taster-{index}`. Inputs: name `type=text` with `maxlength` 40 and `required`; email `type=email`; birth year `type=text`, `inputmode=numeric`, `maxlength=4`.

The editable-table CSS is generalised: `.beer-table` becomes `.edit-table`, used by both tables, and the input rule also covers `input[type="email"]`. A plain rename in `main.css` and `BeersView.fs`.

### 3. Validation and uniqueness errors re-render with 422
`postAdminTaster` and the new `postAdminAddTaster`:
1. state check → redirect with `tasterlocked` / `removelocked` notice (to the Tasters page);
2. `Tasters.validateDetails` → on `Error`, render the Tasters page with status 422 in `Editing`/`Adding` with all errors (`Field` per error);
3. uniqueness against the other tasters: `Tasters.nameTaken` → `NameAlreadyTaken`; for **add** only, `Tasters.findByEmail` → `EmailAlreadyUsed`; also rendered with 422 (steps 2 and 3 together are the pure `validateAdminAdd`/`validateAdminEdit` below);
4. write: `TasterUpdates.updateTaster` / `Tasters.addTaster`; a `NameTaken` from storage (concurrent write) is rendered as `NameAlreadyTaken`; `TasterNotFound` redirects with `unknown`;
5. success → `dc.Invalidate`, redirect 303 to `/{guid}/tasters?notice=tasterupdated|tasteradded#taster-{index}`, the index taken from the refetched list (a rename can move the row).

Error → field mapping: `NameMissing | NameTooLong | NameInvalidCharacters | NameAlreadyTaken` → name; `EmailInvalid | EmailAlreadyUsed` → email; `BirthYearInvalid` → birthYear. (`EmailMissing`/`BirthYearMissing` cannot occur with `validateDetails`.) The messages reuse the existing signup/admin texts (`NameTooLong n`, `InvalidEmail`, `InvalidYear`, `NameTaken`, …); only `EmailAlreadyUsed` is new.

The pure part — validate, then check name and (for add) email against the other tasters — goes in Common as `Tasters.validateAdminAdd currentYear tasters name email birthYear : Result<Taster, TasterAdminError list>` and `Tasters.validateAdminEdit currentYear tasters originalName …`, with `TasterAdminError = Field of TasterFieldError | NameAlreadyTaken | EmailAlreadyUsed`. This makes the rules unit-testable; the handlers only do I/O.
- *Alternative:* keep the uniqueness checks in the handlers, as today. Rejected: the add path doubles them, and they are pure.

Email uniqueness is checked on add only. On edit it stays as today (not checked), to avoid changing the existing edit rules in this change — see Open Questions.

### 4. Admin add
`POST /{guid}/admin/add-taster` (form `name, email, birthYear`), via `adminPost` (anti-forgery, admin role), only when `TasterEdits.canAddOrRemove` (`Setup`). Uses `validateDetails` rules (email and birth year optional), unlike signup (all required): the admin may register someone who does not want to give their age or has no email. The taster gets a token through `Tasters.addTaster`, so they appear on the dashboard with a link and QR code at once. No email is sent.
- *Alternative:* reuse `validateSignup`. Rejected: the point of an admin add is often a guest without an email address.

### 5. Remove and edit endpoints move their responses to the Tasters page
`postAdminRemoveTaster` without `confirm=yes` renders the Tasters page in `ConfirmingRemove` (instead of the dashboard box); success redirects to `/{guid}/tasters?notice=tasterremoved`. `postAdminTaster` redirects/renders the Tasters page too. The form field names are unchanged, so an old dashboard page still open in a tab keeps working.

### 6. Dashboard
`AdminView.tasterEdit`, the `RemoveTaster` case of `AdminConfirm` and the `.taster-edit` styles are removed. The "Taster links" table loses its last column. The `admin-actions` line gets "Edit tasters" (`/{guid}/tasters`) next to "Edit beers". `noticeText` codes for taster edits stay, now shown on the Tasters page; the Tasters page renders `adminNotice` like the Beers page.

### 7. Email masking
Read-only rows show `Email.maskEmail` for everyone, admins included (the page may be on a projector during the tasting). Only the edit row has the full address, as the input value; admin pages are `Cache-Control: no-store`, as for beers.

### 8. Localization
Reused: `EditTaster`, `RemoveTaster`, `ConfirmRemoveTaster`, `ConfirmRemoveTasterButton`, `Save`, `CancelEdit`, `TasterUpdated`, `TasterRemoved`, the name/email/year error texts. Labels combine with the name (`"Edit Kari"` / `"Rediger Kari"`). New, in both languages: `AddTaster` ("Add taster" / "Legg til smaker"), `NewTaster` ("New" / "Ny"), `TasterAdded`, `EmailAlreadyUsed`, `EditTastersLink`, and the visually hidden action-column header if `EditTaster` alone reads badly.

### 9. Verification
As for beers: `dotnet build`, xUnit tests for the new pure validation in Common, and a Playwright MCP pass against a throwaway test event created by the user (log in as global admin once), touching only that event. No committed browser test suite.

## Risks / Trade-offs

- [A name in `?edit=` must match exactly] → Links are generated with `Uri.EscapeDataString`; a mismatch (renamed meanwhile) falls back to `Viewing`, and a save for a vanished name gives `unknown`.
- [Row index changes after a rename or a concurrent signup] → Only used for the fragment and element ids; the worst case is the page scrolling to a neighbouring row.
- [Removing editing from the dashboard] → One extra click for admins who are on the dashboard; the "Edit tasters" link is placed at the top. Old open dashboard forms still post to working endpoints.
- [Admin-added tasters may have no email] → They can not get their link by email; the admin uses copy/QR on the dashboard, as for any taster without email today.
- [The 422 page has the POST URL in the address bar] → Same as the Beers page: a reload re-posts, which is validated again; edits are idempotent, and a repeated add is refused as name taken.

## Migration Plan

UI-only, no stored data changes. Deploy as usual; rollback is a redeploy of the previous build.

## Open Questions

- Should email uniqueness also be enforced when an admin edits a taster (today it is not)? Kept out for now to leave the edit rules unchanged.
