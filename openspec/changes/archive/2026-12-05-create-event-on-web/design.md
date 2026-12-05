## Context

Events are created only by the Console (`BeerTasteStorage.addBeerTaste`, called with a short name, description and date). The event entity has PartitionKey = event GUID and RowKey = short name, so Table Storage does not keep short names unique; the Console finds an event with `getBeerTasteGuid` (a query on RowKey, first match). Event admins already exist (`AdminEmail` on the event, `EventAdmins.roleFor`), but only a global admin can assign one on the event's Home page.

The homepage (`Homepage.fs`) has its own `<head>` and top bar (login widget, language selector) and a static welcome text. `pageContext ctx None` gives it the global-admin role only.

Opening scoring is checked in `postAdminState`: `beers.IsEmpty` → `missingbeers`, `tasters.IsEmpty` → `missingtasters`, inline in the web handler.

Admin emails are built in `postAdminSendLinks`, `postAdminSendResults` and `postAdminSendTest` from `Translations` functions (`ScoringLinkEmailBody name eventName url`, `ResultsEmailBody …`). `EmailMessage` has `To`, `ToName`, `Subject`, `Body`; `From` is always the configured SMTP sender. `adminPost` hides the user; `adminPostAs` passes `user` and `role`.

The pending change `taster-links-on-tasters-page` moves `postAdminSendLinks`' redirects to the Tasters page; it does not touch the email text. This change only touches the message construction, so the two can land in either order.

## Goals / Non-Goals

**Goals:**
- Any logged-in user with a verified email can create an event and is its event admin.
- The homepage is useful: log-in invitation, create form, the user's events.
- Admin-sent emails say who sent them and route replies to that admin.
- Opening scoring needs at least two beers and two tasters, checked in pure, tested Common code.

**Non-Goals:**
- Deleting events, or changing the short name after creation.
- Limits on how many events a user may create, or approval of new users.
- Several admins per event, or transferring an event to another user (a global admin can still change `AdminEmail` on the Home page).
- Changing the Console (it keeps creating events without an event admin; it will find web-created events by short name).
- Showing events where the user is a taster.
- Sending email from the admin's own address (only Reply-To).

## Decisions

### 1. Creator becomes event admin through the existing `AdminEmail`
`addBeerTaste` gets an `adminEmail: string option` parameter (Console passes `None`); the web passes the creator's verified email. No new "owner" field: the role model (`EventAdmins.roleFor`) already does exactly what is needed, and a global admin can reassign the event as today.
- *Alternative*: store the creator's user id as owner. Rejected — a second admin concept next to `AdminEmail`, and sessions without a verified email could own events nobody can reach by email.
- Consequence: a user without a verified email cannot create an event (they could never be its admin). The homepage says so.

### 2. Short name rules and uniqueness in Common
`BeerTasteStorage.validateNewEvent (existingShortNames: string list) shortName description dateText : Result<NewEvent, NewEventError list>` — pure, collects every error, reuses `validateDetails` for description/date. Errors: `ShortNameMissing | ShortNameInvalid | ShortNameTaken | DescriptionTooLong | DateInvalid`. Rules: trimmed, 2–40 chars, `^[A-Za-z0-9_-]+$`, not equal (OrdinalIgnoreCase) to an existing short name.
- The character set keeps the short name safe as a RowKey and inside the OData filter of `getBeerTasteGuid` (no `'`), and usable as a Console argument and Excel file name.
- Existing short names come from a new `BeerTasteStorage.fetchAllBeerTastes storage` (full scan of the small `beertaste` table, mapped with `entityToBeerTaste`).
- *Alternative*: let short names collide (GUID is the real key). Rejected — the Console would pick an arbitrary event.

### 3. `POST /events` and redirect to the dashboard
New handler `postCreateEvent`: `validateAntiforgery` → no user → 401; user without `Email` → 403; validate → on error re-render the homepage with status 422, the entered values and the error list; on success `addBeerTaste … (Some email)` and `303` to `/{guid}/admin?notice=created`. A new notice code `created` ("Your event is created. Add beers and tasters, then open scoring.").
- The dashboard is the right landing page because it links to Beers, Tasters and the event Home page and holds the lifecycle buttons.
- Route is `/events`, not `/{guid}/…`, since there is no event yet. The form posts there from `/`.

### 4. Homepage reads events from storage, not the cache
`homepage` fetches `fetchAllBeerTastes` for a logged-in user and filters with the pure `EventAdmins.isListed globalAdmins eventAdminEmail user`, sorted by `Date` descending then short name. An event is listed when the user's verified email equals its `AdminEmail` (trimmed, case-insensitive), or when the user is a global admin and the event has no `AdminEmail`. A global admin does not see events assigned to another event admin: the list is "my tastings", not a site overview, and those events have someone looking after them. The global admin still has access to them by GUID.
- *Alternative*: list every event for a global admin (`roleFor … |> Option.isSome`). Rejected — the list grows with every user's events and buries the admin's own.
- Consequence: when a global admin assigns an event to someone else, it disappears from their homepage list. A separate "all events" view can be added later if needed. Not logged in → no query. `DataCache` is per event GUID, so there is no list to invalidate; reading storage makes a new event appear at once. The list query is a small scan; fine at this scale.
- `Homepage.view` gets a `HomepageModel` DU: `Visitor | NoVerifiedEmail | SignedIn of events: BeerTaste list * form: CreateEventForm` where `CreateEventForm` holds the entered values and errors (empty on GET, default date = today).
- The homepage sets `Cache-Control: no-store` (content now depends on the user and contains an anti-forgery token).
- The homepage keeps its own layout/top bar; only the content block changes. Old strings `WelcomeMessage`, `NavigateToEvent`, `EventGuidPlaceholder` are removed.

### 5. Minimum for opening scoring as a pure function
`ScoringState.fs` gets `OpenRequirement = NeedsTwoBeers | NeedsTwoTasters` and `OpenScoring.missingRequirements (beerCount: int) (tasterCount: int) : OpenRequirement list` with `[<Literal>] MinBeers = 2` / `MinTasters = 2`. `postAdminState` uses it; the notice codes stay `missingbeers` / `missingtasters` (comma-separated when both, which `noticeText` already supports) with new texts ("needs at least two beers"). `AdminView` shows the same texts as a hint above the "Open scoring" button in `Setup` while the list is non-empty; the button stays enabled (the server refuses anyway).
- *Alternative*: put the check into `ScoringState.transition`. Rejected — `transition` is about states only and takes no counts; adding beers/tasters there would complicate every caller.
- Existing events already in `Scoring` or later are unaffected; the rule only applies on `Setup → Scoring`.

### 6. Sender line and Reply-To
- `EmailMessage` gets `ReplyTo: (string * string) option` (name, address); `toMimeMessage` adds it to `ReplyTo` when set. All existing constructions add `ReplyTo = None`.
- Common gets `AdminSender = Named of name: string * email: string | EmailOnly of email: string` and the pure `Email.adminSender (name: string) (email: string) : AdminSender` (blank name → `EmailOnly`, values trimmed), so the choice is unit-tested.
- `Translations` gets `SentBy: AdminSender -> string` → "Sent by Kari Nordmann (kari@example.com)." / "Sent by kari@example.com.", and `ScoringLinkEmailBody` and `ResultsEmailBody` get one extra `sentBy: string option` argument, appended as the last paragraph when `Some`.
- `postAdminSendLinks` and `postAdminSendResults` switch from `adminPost` to `adminPostAs` to get the user. An admin always has a verified email (roles require it), so the sender is always available; if `user.Email` is somehow `None` the handler sends without a sender line and Reply-To rather than failing.
- The role (event admin vs. global admin) is not printed: the recipients care who sent it, not which kind of admin they are.
- From stays the configured address, so SPF/DKIM keep passing; only Reply-To points to the admin.
- `SignupEmailBody` is unchanged (no admin is involved). The test email uses the same body as the results email, so it shows the sender line too.

## Risks / Trade-offs

- [Two users create the same short name at the same moment; both pass the uniqueness check, and both rows are inserted because the PartitionKeys differ] → Accept: very unlikely at this scale. `getBeerTasteGuid` would then pick one of them for the Console; the web always uses GUIDs. A reservation row keyed by the lower-cased short name could be added later if needed.
- [Anyone with a Google account can create events, so spam events are possible] → Accept for now; events are only reachable by GUID and only listed to their event admin (global admins see only events without an event admin). A per-user limit can be added later.
- [Full scan of `beertaste` on every logged-in homepage view] → The table holds one row per event (tens to hundreds); acceptable. Revisit with a cache if it grows.
- [Raising the opening minimum could block an admin who is mid-setup with one beer] → Intended; the dashboard hint says what is missing before they try.
- [Admin's email address is now visible to all tasters of the event] → They are hosting the tasting and already known to the guests; the email body states it plainly. Global admins sending on behalf of an event admin also expose their address — acceptable, they performed the action.
- [Email body functions change signature in both languages] → Compiler catches every caller; tests cover the sender line in both languages.

## Migration Plan

No data migration: existing events keep their `AdminEmail` (usually none) and state. Deploy as usual; rollback is a redeploy of the previous version (events created meanwhile stay valid, with their `AdminEmail` set).

## Open Questions

- Should a global admin creating an event become its event admin (as specified), or leave it without an assigned admin? Specified as "becomes event admin" for consistency; harmless, since a global admin is admin anyway.
