## Why

Today only the Console can create a beer tasting, and only a global admin can assign an event admin, so every new tasting needs the site owner. Any logged-in user should be able to start their own tasting on the web and run it as its event admin, which is the next step towards a web-only platform. The homepage still tells visitors to type an event GUID into the address bar, which nobody does.

## What Changes

- The homepage (`/`) is rewritten. Today's welcome text ("Welcome to the beer tasting results! … navigate to /{beerTasteGuid}") is removed.
  - Not logged in: a short text "Log in to create your event" and the login button.
  - Logged in with a verified email address: a form to create an event (short name, description, date) and a list of "Your events" (the events the user is the event admin of; for a global admin also the events that have no event admin, such as Console-created and older events), each linking to its Home page and admin dashboard.
  - Logged in without a verified email address: a message that a verified email address is needed to create an event, and no form.
- New endpoint `POST /events` (anti-forgery protected, login required): validates the input, creates the event in `Setup` with the creator's verified email as the event admin, and redirects to the new event's admin dashboard.
- Short names must be unique (case-insensitive) and use only letters a–z, digits, `-` and `_` (2–40 characters), because the Console looks events up by short name and the short name is a table key. Description and date use the existing event-details rules.
- Emails sent by an admin action (taster scoring links and the results email) name the admin who sent them, using their name and verified email address, and set the admin's email as Reply-To. The test results email uses the same text, so the admin sees what tasters will get. The signup confirmation email (sent on the guest's own action, no admin involved) is unchanged.
- **BREAKING (behaviour)**: opening scoring (`Setup` → `Scoring`) requires at least two beers and at least two tasters (today: one of each). The dashboard says what is missing before and after the admin tries.

## Capabilities

### New Capabilities

- `event-creation`: logged-in users create events on the homepage and become their event admin; homepage content for visitors, logged-in users and users without a verified email; the user's list of events; short name rules.

### Modified Capabilities

- `tasting-lifecycle`: "Allowed state transitions" — opening scoring needs at least two beers and two tasters.
- `event-admin`: "At most one event admin" — events created on the web get their creator as event admin (Console-created and older events still have none).
- `scoring-admin`: taster link emails name the admin who sent them (new requirement).
- `results-email`: the results email names the admin who sent it (new requirement).

## Impact

- `BeerTaste.Common/BeerTaste.fs`: short name validation, uniqueness check, `addBeerTaste` with an optional admin email, list of events (all, or by admin email).
- `BeerTaste.Common/ScoringState.fs` (or a small new module): pure check of the minimum beers and tasters for opening scoring.
- `BeerTaste.Common/Email.fs`: optional Reply-To on `EmailMessage`.
- `BeerTaste.Web/templates/Homepage.fs`: new content; `Program.fs`: `homepage` handler with the user's events, new `POST /events` handler and route, open-scoring check, sender details in `postAdminSendLinks` and `postAdminSendResults`.
- `BeerTaste.Web/templates/AdminView.fs`: hint in `Setup` while the minimum is not met.
- `BeerTaste.Web/Localization.fs`: new homepage, create-form, validation and email strings; changed `MissingBeers`/`MissingTasters`; email bodies get a sender line; removed `WelcomeMessage`, `NavigateToEvent`, `EventGuidPlaceholder` (English and Norwegian).
- `BeerTaste.Tests`: tests for short name validation, the open-scoring minimum and the email sender line.
- The Console is unchanged (still creates events without an event admin). No new tables.
