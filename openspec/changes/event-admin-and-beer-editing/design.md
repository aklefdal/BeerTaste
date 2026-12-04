## Context

This design assumes `taster-signup` is implemented: `Tasters.validateEmail`, `TasterEdits` in `ScoringState.fs`, the `AdminConfirm` DU in `AdminView.fs`, the `?notice=` codes and the PRG pattern in the admin handlers.

**How admin works today**
- `Users.isAdmin adminEmails user` is global: a verified email in `BeerTaste:AdminEmails`.
- `Program.pageContext ctx` sets `Layout.PageContext.IsAdmin` from that check, without knowing the event. `requireAdmin` and `requireResultsVisible` both use it.
- `adminPost` fetches the event from storage after `requireAdmin` has passed.

**The event row**
- `beertaste` table: PartitionKey = event GUID, RowKey = short name.
- Properties `Description`, `Date` (`yyyy-MM-dd`), `ScoringState` and `ResultsSentAt`/`ResultsSentCount`, changed with merge updates (`setScoringState`, `recordResultsSent`).
- The Console looks events up by short name (`getBeerTasteGuid`) and creates them with `addBeerTaste`.

**Beers**
- Partitioned by event GUID, RowKey = beer id (an integer as a string).
- Scores reference beers by id (`BeerId|TasterName` RowKey).
- Today beers are only written by the Console: delete everything, then insert. They are read through `DataCache` (10-minute TTL, `dc.Invalidate guid` after web writes).

**Pages**
- `/{guid}` (`BeerTasteView`) and `/{guid}/beers` (`BeersView`) are read-only and use `Layout.layout`, which supports the Firebase login widget.

## Goals / Non-Goals

**Goals:**
- Admin rights are decided per event, by one pure, unit-tested function in Common.
- An assignment change takes effect on the next request, including revoking it.
- Edit beers and event details on the pages where they are shown, without JavaScript, using the existing anti-forgery, PRG and confirm patterns.
- No new tables. Existing events behave as before.

**Non-Goals:**
- Creating events on the web. The Console still creates them, and a global admin then assigns the event admin.
- More than one event admin, or other roles such as a co-host.
- Changing the short name (the storage key the Console uses).
- Changing beer ids, reordering beers, or renumbering after a removal.
- Changing the Console. Its Beers push in `Setup` still replaces all beers (see Risks).
- Inviting the event admin by email. The global admin tells them in person.

## Decisions

### 1. Event admin stored as an `AdminEmail` property on the event row
`BeerTaste` gets `AdminEmail: string option`, stored trimmed and in the case it was entered. `BeerTasteStorage.setAdminEmail storage beerTaste (email: string option)` does a merge update. Because a merge cannot remove a property, `None` is written as `""`, and `entityToBeerTaste` reads both a missing and an empty value as `None`. `beertasteToEntity` writes it only when it is `Some`.
- *Alternative:* a separate `eventadmins` table, or a relation on the user. Rejected: "only one admin" fits a single property, and this needs no new table and no join.
- *Alternative:* store the `User.UserId`. Rejected: the user wants recognition by login email, and an email can be assigned before that person has ever logged in.

### 2. One pure authorization function
A new `EventAdmins.fs` in Common, after `Users.fs` and `BeerTaste.fs`:
```fsharp
type AdminRole = GlobalAdmin | EventAdmin
module EventAdmins =
    val roleFor : globalAdmins: string list -> eventAdminEmail: string option -> user: User -> AdminRole option
    val canAssignAdmin : AdminRole option -> bool   // only GlobalAdmin
```
`roleFor` returns `GlobalAdmin` first (via `Users.isAdmin`), then `EventAdmin` when the user's verified email equals the event's email (trimmed, `OrdinalIgnoreCase`), otherwise `None`. A user without `Email` (not verified) always gets `None`. `Users.isAdmin` stays as the global check. Unit tests cover case and whitespace, unverified users, the empty assignment, and an event admin with no rights on another event.

### 3. Page context and gates become per event
- `Layout.PageContext` replaces `IsAdmin: bool` with `AdminRole: AdminRole option`, plus a helper `isAdmin page`.
- `Program.pageContext ctx (beerTaste: BeerTaste option)` computes the role from the `PageSettings` admin list and the event's `AdminEmail`. Event pages pass `dc.FetchBeerTaste guid`; the homepage `/` passes `None`, so only global admins get a role there.
- `requireAdmin` changes to `requireAdmin storage guid (handler: User -> AdminRole -> BeerTaste -> EndpointHandler)`. It keeps the order "not a GUID → 404, not logged in → 401", then fetches the event **from storage** (unknown → 404, as `adminPost` does today), then checks the role (none → 403). Reading from storage instead of the cache means a revoked event admin loses access on their very next request.
- `adminPost` uses the event that `requireAdmin` returns and no longer fetches it again.
- `requireResultsVisible` uses the role from the cached event. The cache is invalidated when the assignment changes.
- *Alternative:* keep a global `IsAdmin` and add a separate per-event check only in handlers. Rejected: the navigation link and results visibility would then disagree with the dashboard gate.

### 4. Edit forms on the pages that show the data, posting to `/{guid}/admin/*`
- **Home page** (`/{guid}`): when the viewer is admin for the event, a form posts to `POST /{guid}/admin/event` with `description` and `date` (`<input type="date">`). For a global admin it also has `adminEmail`. For an event admin the assignment is shown read-only.
  - The handler validates with pure `BeerTasteStorage.validateDetails` (description ≤ 200 characters, date parsed as `yyyy-MM-dd`) and `Tasters.validateEmail` for a non-empty admin email.
  - If an event admin posts an `adminEmail` that differs from the stored one, the request is refused with notice `adminlocked`. This uses `EventAdmins.canAssignAdmin`.
  - Description and date are saved with one merge update, `BeerTasteStorage.updateDetails`.
  - The handler redirects with 303 to `/{guid}?notice=eventupdated|invaliddate|descriptiontoolong|invalidemail|adminlocked`.
- **Beers page** (`/{guid}/beers`): when the viewer is admin for the event, each row gets a `<details><summary>Edit</summary>` form, the same pattern as the taster edit in `taster-signup`, posting to `POST /{guid}/admin/beer` with `beerId` and all the fields.
  - In `Setup` there is also an add form (`POST /{guid}/admin/add-beer`) and a remove button per row (`POST /{guid}/admin/remove-beer` with `beerId`).
  - A remove without `confirm=yes` re-renders the Beers page with a confirmation box (`BeersView` takes a `confirmRemove: int option`), the same as the dashboard's `AdminConfirm`.
  - Results come back as a PRG redirect to `/{guid}/beers?notice=…`.
- Both views take an `adminForms: AdminForms option`: the anti-forgery renderer, the role, the notice and the confirmation. It is `Some` only for admins of the event, so visitors get exactly today's markup.
  - Responses rendered with forms set `Cache-Control: no-store`, because they contain an anti-forgery token.
  - Notice codes are mapped by a shared `noticeText`, which is extended and moved so all three pages can use it.
- Every write calls `dc.Invalidate guid`.
- *Alternative:* put the beer and event editing on the admin dashboard. Rejected: the user asked for the Home and Beers pages to be editable, and the dashboard is already long. The dashboard gets links to both pages.

### 5. Beer validation and single-beer writes in Common
- `Beers.parseDecimal` accepts `,` or `.` and parses with the invariant culture.
- `Beers.validateBeer (id: int) (input: BeerInput) : Result<Beer, BeerFieldError list>`. `BeerInput` holds the raw form strings. The DU `BeerFieldError` covers: name missing, field too long, bad ABV, bad volume, bad price.
- Limits: name 1–100 characters; type, origin, producer and packaging ≤ 100; ABV 0–100; volume > 0 and ≤ 100; price ≥ 0. Every error is collected, as in `Tasters.validateSignup`.
- `Beers.nextBeerId beers = (max id) + 1`, or 1 when there are no beers.
- Writes:
  - `Beers.addBeer storage guid beer` uses `AddEntity`. A 409 means two admins added at once: the handler fetches again, takes the next id and retries once.
  - `Beers.updateBeer` uses `UpdateEntity(ETag.All, Replace)`. A 404 means the beer is gone and gives notice `unknownbeer`.
  - `Beers.removeBeer` uses `DeleteEntity`.
- Removal is only allowed in `Setup`. Score rows do not exist before scoring opens (`ensureMatrix`), and there is no transition back to `Setup`, so no scores are orphaned.
- Ids are never reused or renumbered within an event. A removed id leaves a gap, which the views handle because they list beers sorted by id.

### 6. State rules next to `TasterEdits`
`BeerEdits.canEdit state` (`Setup`/`Scoring`/`Closed`) and `BeerEdits.canAddOrRemove state` (`Setup`) go in `ScoringState.fs` and are unit-tested. Event details have no state rule: they can be edited in every state. Handlers check the rule before writing and answer with `beerslocked` / `beeraddremovelocked`.

### 7. Docs and the Console
- `CLAUDE.md` and `.github/copilot-instructions.md`: global vs event admin, the `AdminEmail` property, the new routes, and a warning that a Console Beers push in `Setup` replaces web-edited beers.
- The Console prints the admin dashboard link as before.

## Risks / Trade-offs

- [The Console Beers push in `Setup` deletes beers added or edited on the web] → Documented, as for tasters. Admins should not push beers once they edit on the web. Removing the Console is the long-term fix (`PLAN.md`).
- [An event admin email is assigned to someone who has not verified that address with Firebase] → They are not admin until Firebase reports the email as verified. This is the same rule as for global admins.
- [Someone who controls the assigned address gets admin for the event] → This is intended. Only global admins can assign, and the assignment can be cleared at once, with effect on the next request because the gate reads from storage.
- [Pages now look up the event to build the page context] → The event is cached in `DataCache` and these handlers already fetch it, or can share the same cached value.
- [Changing `PageContext` touches every template and handler] → The change is mechanical (`page.IsAdmin` → `isAdmin page`), and the compiler finds every call site.
- [Gaps in beer ids after removal in `Setup`] → Accepted. The ids are labels on the bottles and do not need to be contiguous.
- [Two admins edit the same beer at once] → Last write wins. This is acceptable for a living-room event.

## Migration Plan

No data migration. Existing events have no `AdminEmail`, so only global admins can run them, as today. Deploy via CI as usual. Rolling back to the previous build ignores the new `AdminEmail` property and the web-edited beers stay valid. Event admins simply lose access until the change is redeployed.

## Open Questions

- After `taster-signup` is archived, check the names this design takes from it: `TasterEdits`, `AdminConfirm`, `Tasters.validateEmail`, `noticeText`, and the delta for "Beers and tasters are frozen after Setup". Update this change to match.
