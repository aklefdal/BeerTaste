## Context

Builds on `event-admin-and-beer-editing` (archived 2026-12-04). That change added the beer endpoints `POST /{guid}/admin/beer|add-beer|remove-beer`, the pure `Beers.validateBeer` and the `BeerEdits.canEdit`/`canAddOrRemove` state rules. None of these change here.

**How the Beers page works today (`templates/BeersView.fs`)**
- `view beerTaste language page beers adminForms confirmRemove` renders one table.
- For admins of the event, the last column holds a `<details>` with a stacked edit form (label + input per field), plus a "Remove beer N" text button that POSTs without `confirm`.
- The add form is a separate `<section>` below the table.
- A remove POST without `confirm=yes` re-renders the page with a confirm box at the top (`renderBeers … (Some beer.Id)`).
- Validation errors redirect to `/{guid}/beers?notice=code1,code2`. The input is lost.
- `adminForms ctx beerTaste notice` is `Some` only for admins of the event (`EventAdmins.roleFor`), so non-admins never get forms. Admin pages are `Cache-Control: no-store`.
- Styles: `Layout.adminFormStyles` (inline `<style>`) and `wwwroot/main.css`. There is no icon set. The top nav uses an emoji.

## Goals / Non-Goals

**Goals:**
- Edit a beer in its own table row (cells become inputs), add a beer as a new row at the bottom, and delete with an icon and an in-row confirmation.
- Show controls only to admins of the event, and only for actions the event's state allows.
- Work without JavaScript, as today, with the same POST endpoints, anti-forgery and server-side checks.
- Keep the entered values when validation fails.
- Lay a small base (icon helper, editable-table CSS) that the Tasters page can reuse later.

**Non-Goals:**
- Changing what can be edited, the validation limits, the state rules or storage.
- Client-side editing (fetch/JSON endpoints), several rows in edit mode at once, or reordering beers.
- Restyling other pages. The Tasters page and the dashboard follow in later changes.

## Decisions

### 1. Server-rendered row modes, chosen by the query string
The page is rendered in one of four modes:
```fsharp
type BeerRowMode =
    | Viewing
    | Editing of beerId: int * input: BeerInput * errors: BeerFieldError list
    | Adding of input: BeerInput * errors: BeerFieldError list
    | ConfirmingRemove of beerId: int
```
`GET /{guid}/beers` reads `?edit={id}`, `?remove={id}` or `?add=1` (in that order of precedence). It turns the request into a mode only when **all** of these hold:
- the viewer is admin for the event (`adminForms` is `Some`);
- the state allows the action (`BeerEdits.canEdit` for edit; `BeerEdits.canAddOrRemove` for remove and add);
- the beer id exists.

Otherwise the mode is `Viewing`. `Editing` from a GET starts from the stored beer, converted to `BeerInput` and shown with invariant-culture numbers, as today.

The edit and delete icons and the "Add beer" button are plain links (`?edit=3#beer-3`, `?remove=4#beer-4`, `?add=1#new-beer`). Cancel is a link back to `/{guid}/beers#beer-3`. The fragment scrolls the row into view.
- *Alternative:* JavaScript that toggles the row in place. It would be faster, but it breaks the no-JS rule of the spec and needs a second rendering path. A small enhancement (no reload) can be added later on top of the same markup.
- *Alternative:* keep `<details>` but lay it out as a row. Rejected, because the cells themselves would not become inputs.

### 2. One form per page, linked to the row's inputs with the `form` attribute
HTML does not allow a `<form>` around `<td>`s. The editing or adding row therefore puts a `<form id="beer-form" method="post">` with the anti-forgery token, the hidden `beerId` and the save button in its last cell. The inputs in the other cells use `form="beer-form"`. Only one row is in a form mode at a time, so one fixed id is enough. The confirm-remove row has its own small form in the last cell (hidden `beerId`, `confirm=yes`), and the confirmation text spans the data cells (`colspan`).
- *Alternative:* a form per cell, or a `display: contents` form around the row. Rejected: the first does not submit all fields together, and the second is invalid HTML that browsers repair unpredictably.

### 3. Validation errors re-render instead of redirecting
When `validateBeer` fails, `postAdminBeer` and `postAdminAddBeer` render the Beers page with status 422, in mode `Editing(id, input, errors)` or `Adding(input, errors)`, with the submitted `BeerInput`. Other outcomes stay PRG redirects with notice codes:
- success: `?notice=beerupdated#beer-{id}` and `?notice=beeradded#beer-{id}`;
- state locked or unknown beer: as today.

In the error row:
- every invalid input gets `aria-invalid="true"` and a CSS class;
- the first invalid input gets `autofocus`, which scrolls to the row even though the URL is the POST URL;
- a full-width row right below it lists the messages (`role="alert"`), from the same `noticeText` mapping as the codes (`beerErrorCodes` → texts).

The mapping from `BeerFieldError` to field name is a small function in `BeersView.fs`.

`postAdminRemoveBeer` without `confirm=yes` renders mode `ConfirmingRemove` instead of today's top-of-page box. This keeps old clients working.
- *Alternative:* redirect with the input in the query string. Rejected: it is ugly, the URL length is limited, and the text could end up in logs.

### 4. Inline SVG icons in a `templates/Icons.fs` module
A few 20×20 stroke icons (pencil, trash, check, x, plus) as Oxpecker `raw` SVG strings with `aria-hidden="true"` and `focusable="false"`, and `currentColor` so they follow the theme. The accessible name sits on the link or button: `aria-label` and `title`, for example `"{t.EditBeer} {id}"`. That gives both the screen reader name and the tooltip. `Icons.fs` is compiled before `BeersView.fs`.
- *Alternative:* an icon font or a CDN script. Rejected: it adds a third-party request, and `ScoringLayout` already avoids them. Emoji were also rejected, because they render inconsistently across platforms.

### 5. Editable-table styles in `main.css`
New classes: `.table-scroll` (a horizontal-scroll wrapper, so wide edit rows do not break the layout on phones), `.beer-table`, `tr.editing`, `td.actions`, `.icon-button` (a borderless square button or link with a hover/focus background and a visible `:focus-visible` outline) and `.icon-button.danger`, plus `input[aria-invalid=true]`. Inputs fill their cell (`width: 100%`, `box-sizing: border-box`), and the numeric cells are right-aligned. The unused `.admin-edit` rules for the beer forms are removed from `adminFormStyles` once nothing else uses them. `admin-notice` and `admin-confirm` stay, because the dashboard and Home page use them.

### 6. Labels for inputs in cells
Each input gets `aria-label` with the column name (`t.Name`, `t.AbvLabel`, …), because the visual label is the column header. The existing ids (`beer-{id}-name`, `new-beer-name`) are kept for testing and autofocus.

### 7. Localization
The existing `EditBeer`, `RemoveBeer`, `AddBeer`, `Cancel`, `Save`, `ConfirmRemoveBeer` and `ConfirmRemoveBeerButton` strings are reused. Tooltips and labels combine them with the id (`"Edit beer 3"` / `"Rediger øl 3"`). New strings are only added where needed: `CancelEdit` ("Cancel" / "Avbryt"), and the label for the new beer's id cell (`NewBeer`: "New" / "Ny"), in both languages.

### 8. Browser verification with the Playwright MCP, not an automated suite
The new behaviour is mostly about rendering and interaction, which the xUnit tests (Common only) do not cover. It is checked during implementation by driving the running web app with the Playwright MCP tools:
- `browser_snapshot` (accessibility tree) checks the icon names, input labels, `aria-invalid` and which controls are present;
- `browser_click`, `browser_fill_form` and `browser_navigate` do the flows;
- `browser_resize` checks narrow screens;
- `browser_take_screenshot` gives a visual check;
- `browser_run_code_unsafe` opens a second browser context with `javaScriptEnabled: false` (copying the session cookie) for the no-JS check, and one without cookies for the visitor check.

**Preconditions (done by the user, since they need interaction or credentials):**
- a throwaway test event in `Setup`, created with the Console (it prompts for description and date), in the storage account the local web app uses;
- logging in once as a global admin in the Playwright browser window (Firebase popup).

The agent then only touches that test event. It moves the event through `Scoring`, `Closed` and `Presented` from the dashboard, and back to `Closed` at the end.
- *Alternative:* a committed Playwright test project (`Microsoft.Playwright` + xUnit) in CI. Rejected for now. It would need a test login that bypasses Firebase (a security risk if misconfigured), plus Azurite or a storage account in CI. It can be revisited once there is more UI to protect.

## Risks / Trade-offs

- [The browser checks run against a real storage account] → They use a dedicated throwaway event only, and the agent confirms its short name/GUID with the user before writing anything.

- [The 422 page has the POST URL in the address bar, so a reload re-posts] → It is the same as today's confirm-remove page. The post is idempotent for edits and validated again. The Cancel link and a successful save lead back to `/beers`.
- [An admin edits a row while another admin removes that beer] → Save gives the existing `unknownbeer` notice, and `?edit=` for a missing id falls back to `Viewing`.
- [A wide table with 8 inputs is cramped on phones] → `.table-scroll` scrolls horizontally, and the inputs have a minimum width. A card layout for narrow screens can follow later.
- [The `form` attribute on inputs] → It is supported by all current browsers. Very old browsers would submit without the fields, and `validateBeer` would then refuse the save (name missing). Nothing is lost.
- [Links like `?edit=3` are GETs] → They only change rendering. All writes are still POSTs with anti-forgery and admin checks. The pages for admins are `no-store`, as today.
