## 1. Common: event creation

- [x] 1.1 Add `adminEmail: string option` to `BeerTasteStorage.addBeerTaste` (stored trimmed when `Some`); update the Console call to pass `None`
- [x] 1.2 Add `BeerTasteStorage.fetchAllBeerTastes storage : BeerTaste list` (scan of the `beertaste` table via `entityToBeerTaste`)
- [x] 1.3 Add `NewEventError` (`ShortNameMissing | ShortNameInvalid | ShortNameTaken | DescriptionTooLong | DateInvalid`) and pure `BeerTasteStorage.validateNewEvent existingShortNames shortName description dateText : Result<string * string * DateOnly, NewEventError list>` (trimmed, 2–40 chars of `A–Z a–z 0–9 - _`, unique case-insensitively, reuses `validateDetails`, collects every error)
- [x] 1.4 Tests for `validateNewEvent`: valid input, missing/too short/too long name, invalid characters (space, `/`, `'`, `ø`), name taken with other casing, several errors at once, trimming

## 2. Common: opening minimum and email sender

- [x] 2.1 In `ScoringState.fs` add `OpenRequirement = NeedsTwoBeers | NeedsTwoTasters`, `MinBeers`/`MinTasters` = 2 and pure `OpenScoring.missingRequirements beerCount tasterCount`
- [x] 2.2 Tests for `missingRequirements`: (2,2) → none, (1,5) → beers, (5,1) → tasters, (0,0) and (1,1) → both
- [x] 2.3 Add `ReplyTo: (string * string) option` to `EmailMessage`, set it in `toMimeMessage`; add `ReplyTo = None` to existing constructions
- [x] 2.4 Add `AdminSender` (`Named | EmailOnly`) and pure `Email.adminSender name email` (blank name → `EmailOnly`, trimmed); tests for both cases
- [x] 2.5 Test that `toMimeMessage` (or a pure wrapper) sets Reply-To only when given

## 3. Web: open-scoring minimum

- [x] 3.1 `postAdminState` (`Open`): use `OpenScoring.missingRequirements`; redirect with `missingbeers`, `missingtasters` or both comma-separated
- [x] 3.2 Change `MissingBeers`/`MissingTasters` texts (English and Norwegian) to "at least two beers/tasters are needed to open scoring"
- [x] 3.3 `AdminView`: in `Setup`, show the missing requirements as a hint above "Open scoring" (renderAdmin passes beer and taster counts)

## 4. Web: sender in admin emails

- [x] 4.1 Add `SentBy: AdminSender -> string` to `Translations` (English and Norwegian) and an extra `sentBy: string option` argument to `ScoringLinkEmailBody` and `ResultsEmailBody`, appended as the last paragraph
- [x] 4.2 `postAdminSendLinks` and `postAdminSendResults`: switch to `adminPostAs`; build the sender from `user.Name`/`user.Email` with `Email.adminSender`; set `ReplyTo` to the admin; no sender line or Reply-To if the user has no email
- [x] 4.3 `postAdminSendTest`: same sender line (the admin themselves); `SignupEmailBody` and the signup handler unchanged (`ReplyTo = None`)

## 5. Web: homepage and create endpoint

- [x] 5.1 Translations (English and Norwegian): log-in invitation ("Log in to create your event"), verified-email-needed message, create-form heading and labels (short name with hint about allowed characters, description, date), create button, "Your events" heading, Home/Admin link texts, error texts for every `NewEventError`, notice `EventCreated`; remove `WelcomeMessage`, `NavigateToEvent`, `EventGuidPlaceholder`
- [x] 5.2 Rewrite `Homepage.view` content with a `HomepageModel` (`Visitor | NoVerifiedEmail | SignedIn of BeerTaste list * CreateEventForm`); `CreateEventForm` holds entered values and errors; form posts to `/events` with `FormHelpers.antiforgeryInput`, works without JavaScript, shows errors next to the fields; event list with short name, description, date, links to `/{guid}` and `/{guid}/admin`
- [x] 5.3 `homepage` handler: build the model from the current user, `fetchAllBeerTastes` filtered by `EventAdmins.isListed` (see 5.6) and sorted by date descending then short name; default date today; set `Cache-Control: no-store`
- [x] 5.4 Add `postCreateEvent` handler: anti-forgery, 401 without user, 403 without verified email, `validateNewEvent` against `fetchAllBeerTastes` short names; 422 re-render of the homepage with values and errors; on success `addBeerTaste … (Some email)` and 303 to `/{guid}/admin?notice=created`
- [x] 5.5 Register `POST /events`; add `created` to `noticeText`
- [x] 5.6 Add pure `EventAdmins.isListed globalAdmins (eventAdminEmail: string option) user : bool` (own verified email = event's admin email, trimmed and case-insensitive; or global admin and no event admin; never without a verified email); use it in the homepage handler; tests: own event, event without admin for global admin and for a normal user, another admin's event for global admin, user without verified email

## 6. Docs and verification

- [x] 6.1 Update `CLAUDE.md` and `.github/copilot-instructions.md`: homepage and `POST /events`, `addBeerTaste` admin email, `fetchAllBeerTastes`, `validateNewEvent`, `OpenScoring.missingRequirements` (two beers, two tasters), `ReplyTo`/`AdminSender` and the sender line in admin emails
- [x] 6.2 Run `.\Format.ps1`, `dotnet build` and `dotnet test`
- [x] 6.3 Check manually: homepage logged out (invitation only), logged in (form + your events; a global admin sees own events and events without an event admin, not those assigned to others), create with errors (422, values kept), create OK (lands on dashboard, appears in list, creator is admin, other users get 403); opening scoring refused with 1 beer or 1 taster and hint shown; send links and results show "Sent by …" and Reply-To the admin, in English and Norwegian
