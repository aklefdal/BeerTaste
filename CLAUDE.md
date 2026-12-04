# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Git Workflow

**NEVER commit.** Leave all changes in the working tree — the user commits and pushes themselves. This applies even when the work is finished, verified, and formatted, and even when working on a PR branch. Do not run `git commit`, `git push`, `git merge`, or create commits in any other way (including `gh pr create`) unless explicitly asked to in that message.

**OpenSpec-only changes: do not build.** If the only files changed are under `openspec/` (proposals, designs, specs, tasks, archiving/syncing), skip `dotnet build`, `dotnet test` and `.\Format.ps1` — they verify nothing there. CI skips these changes too (`paths-ignore: openspec/**`).

## Project Overview

BeerTaste is an F# (.NET 11) system for running beer tasting events: beers, tasters and scores are entered (today via Excel + a console app), stored in Azure Table Storage, and analysed statistically (best beers, most controversial, deviant/similar tasters, correlation with ABV, price per ABV and taster age). Results are presented by an Oxpecker web app deployed to Azure (`beertaste.azurewebsites.net`).

Direction of travel (see `PLAN.md`): the app is evolving into a web-only, Kahoot-style interactive tasting platform with Firebase login; the Console project is expected to be removed eventually. Server-side auth (users, sessions) is already in place. Larger changes are planned with OpenSpec (`openspec/`, skills in `.claude/skills/openspec-*`).

## Commands

```powershell
dotnet build                                              # all projects (BeerTaste.sln)
dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj        # xUnit tests
dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj --filter "FullyQualifiedName~ScoresTests"   # single test module/test

dotnet run --project BeerTaste.Console/BeerTaste.Console.fsproj -- <short-name>   # console workflow for one event
dotnet run --project BeerTaste.Web/BeerTaste.Web.fsproj                           # web app (http://localhost:5000)

.\Format.ps1          # dotnet tool restore + dotnet fantomas .   (run after editing F# code)
.\Check-Format.ps1    # dotnet fantomas . --check  — CI fails on unformatted code

cd scripts; dotnet fsi BeerTaste.Report.fsx   # legacy analysis scripts; must run from scripts/ (Excel files referenced by name)
```

CI (`.github/workflows/main_beertaste.yml`): on push to `main` and on pull requests to `main` → fantomas check → `dotnet build -c Release` → `dotnet test` → `dotnet publish` of `BeerTaste.Web`. Only runs on `main` (push or manual dispatch) upload the artifact and deploy to the Azure Web App; PR runs stop after publish. Pushes and PRs that only change `openspec/**` do not trigger CI.

## Architecture

```
BeerTaste.Common  (domain types, Azure Table Storage, statistics, email)
    ├─→ BeerTaste.Console  (Excel I/O via EPPlus, CLI via Spectre.Console)
    ├─→ BeerTaste.Web      (Oxpecker/ASP.NET Core, Firebase auth)
    └─→ BeerTaste.Tests    (xUnit, tests Common)
scripts/*.fsx  — standalone legacy scripts reading Excel directly (do not reference the projects)
```

### Strict dependency boundaries

| Dependency | Common | Console | Web |
|---|---|---|---|
| Azure.Data.Tables, MailKit, FSharp.Stats | ✅ (owns storage, email, stats) | ❌ | ❌ |
| EPPlus, Spectre.Console, System.Console | ❌ | ✅ (exclusive) | ❌ |
| ASP.NET Core, Oxpecker, FirebaseAdmin | ❌ | ❌ | ✅ (exclusive) |

All Azure Table Storage access goes through Common; Console and Web only do presentation/I/O. Put pure domain logic in Common so it can be unit-tested.

### BeerTaste.Common

- Files declare `namespace BeerTaste.Common` with a type at top level and a module of operations (e.g. `type User = ...` then `module Users = ...`).
- `Storage.fs`: `BeerTasteTableStorage` creates the seven tables: `beertaste`, `beers`, `tasters`, `tastertokens`, `scores`, `users`, `sessions`.
- Key strategy: event (`beertaste`) row key is the short name and holds a GUID; beers/tasters/scores are partitioned by that BeerTaste GUID. Users: PartitionKey = auth scheme (`"Firebase"`), RowKey = account id. Sessions: keyed by session GUID, expire after 90 days, `LastActiveAt` updated at most hourly; they carry the user's email only when Firebase reported it verified. Taster tokens (`tastertokens`): PartitionKey = secret token (32 hex chars), RowKey = `""`, properties `BeerTasteGuid`, `TasterName`; the token is also stored on the taster entity.
- Entities use plain `TableEntity` with `xxxToEntity` / `entityToXxx` conversion functions. Beers are replaced with delete-then-insert by the Console push; single beers (web) with `Beers.addBeer` (`AddEntity`, `BeerIdTaken` on 409; the id is `Beers.nextBeerId` = highest + 1, ids are never renumbered), `Beers.updateBeer` (Replace with `ETag.All`, `BeerNotFound` on 404) and `Beers.removeBeer`. Beer form validation is pure: `Beers.validateBeer id input` (`BeerInput` raw strings → `Result<Beer, BeerFieldError list>`, collects every error; name 1–100 chars, other text ≤ 100, ABV 0–100, volume > 0 and ≤ 100, price ≥ 0) with `Beers.parseDecimal` (comma or period). Tasters with `Tasters.replaceTasters` (keeps tokens of unchanged names, used by the Console push); single tasters with `Tasters.addTaster` (signup: new token, 409 = name taken), `Tasters.removeTaster` (taster and token row) and `TasterUpdates.updateTaster` (detail-only edit keeps the token; a rename moves score rows with `Scores.moveScores`/`Scores.renamePlan`, then the taster row, then the token row, and a retry finishes a half-done rename; `TasterUpdates.fs` comes after `Scores.fs`). Signup validation is pure: `Tasters.validateSignup` (all fields required), `validateDetails` (admin edit, email/birth year optional), `nameTaken`/`findByEmail` (case-insensitive, trimmed); the Tasters page uses `Tasters.validateAdminEdit` (`validateDetails` + name unique among the other tasters) and `Tasters.validateAdminAdd` (also email unique), both `Result<Taster, TasterAdminError list>` (`Field of TasterFieldError | NameAlreadyTaken | EmailAlreadyUsed`, every error collected); names are at most 40 chars without `| / \ # ?` or control chars. Scores are only written one at a time (`Scores.upsertScore`) or filled in with empty rows (`Scores.ensureMatrix`).
- `ScoringState.fs`: event lifecycle `Setup -> Scoring -> Closed -> Presented` (reopen `Closed -> Scoring`, back to closed `Presented -> Closed`) via the pure `ScoringState.transition`; `ScoreWrites.canWrite` (taster: `Scoring`; admin: `Scoring`/`Closed`; nobody in `Setup`/`Presented`); `ResultsVisibility.canSee` (admins of the event always, everyone else only in `Presented`); `TasterEdits.canEdit` (admin edits of taster details: `Setup`/`Scoring`/`Closed`) and `TasterEdits.canAddOrRemove` (signup and removal: `Setup` only); `BeerEdits.canEdit` (admin edits of beer details: `Setup`/`Scoring`/`Closed`) and `BeerEdits.canAddOrRemove` (`Setup` only). Event details have no state rule. Events without a stored state are `Presented` (their results stay public); an unreadable state is `Closed`.
- `BeerTaste.fs`: the event entity also holds `ResultsSentAt` (ISO 8601) and `ResultsSentCount` (`ResultsSent` on the record), written with the merge update `recordResultsSent`; the state is changed with the merge update `setScoringState`. Optional `AdminEmail` = the assigned event admin (merge update `setAdminEmail`; a cleared assignment is written as `""` and read as `None`). Description and date are changed with the merge update `updateDetails`, validated by the pure `validateDetails` (description ≤ 200 chars, date `yyyy-MM-dd`). The short name (RowKey, used by the Console) never changes.
- `EventAdmins.fs`: `AdminRole = GlobalAdmin | EventAdmin`. `EventAdmins.roleFor globalAdmins eventAdminEmail user` — a verified email in `BeerTaste:AdminEmails` is `GlobalAdmin` (admin for every event), one equal to the event's `AdminEmail` (trimmed, case-insensitive) is `EventAdmin` (that event only); no verified email = no role. `canAssignAdmin`: only `GlobalAdmin` may set/change/clear the event admin.
- `Scores.fs`: `ScoreValue: int option` (missing score = `None`, valid values 1–10); `Results.fs` converts to float only for statistics.
- `Email.fs`: SMTP via MailKit. Bodies are written as plain text; every email is sent as text plus an HTML alternative generated by `textToHtml` (clickable links, needed for Outlook). Only the web sends email: tasters' scoring links (`scoringLinkRecipients`) and the results email (`resultsRecipients`); SMTP settings go through `configFromSettings`.
- Compilation order in the `.fsproj` matters (e.g. `Users.fs` before `EventAdmins.fs` before `Sessions.fs` before `Scores.fs`; `EventAdmins.fs` also needs `BeerTaste.fs`).

### BeerTaste.Console

Event workflow for `<short-name>`, orchestrated in `Program.fs` with an `option { }` CE (FsToolkit.ErrorHandling), each step returning `Option`: load config (`Configuration.fs`) → create/look up event → read & verify Beers and Tasters sheets from the event's Excel file (copied from the `BeerTaste.xlsx` template into `BeerTaste:FilesFolder`, default `./BeerTastes`) → push to Azure (only while the event is in `Setup`; otherwise the push is skipped with a "locked" message) → print the admin dashboard link. **Warning:** the Tasters push replaces all tasters, so it deletes tasters who signed up on the web (`/{guid}/join`); do not push tasters once web signup is in use. Likewise the Beers push replaces all beers, including beers added or edited on the web; do not push beers once they are edited on the web. Scoring, presenting the results and the results email are done on the web.

- Scores are owned by the web (taster scoring page + admin dashboard). The Console never creates, reads, writes or deletes scores in Excel or Azure.
- EPPlus license: `ExcelPackage.License.SetNonCommercialPersonal("Alf Kåre Lefdal")` in `Program.fs`.
- Excel numbers use Norwegian format (comma decimal) — use `norwegianToFloat`.
- Excel sheets: `Beers` (A–I: Id, Name, BeerType, Origin, Producer, ABV, Volume, Price, Packaging), `Tasters` (A–C: Name, Email, BirthYear) and generated `TastersSchema` (printable beer list). There is no `ScoreSchema` sheet anymore.

### BeerTaste.Web

- `Program.fs` contains everything wiring-related: `DataCache` (wraps storage with `IMemoryCache`, 10-min TTL per `beerTasteGuid`; every web write must call `dc.Invalidate guid`, and the scoring page/admin dashboard read scores and state directly from storage), endpoint handlers, routes, middleware pipeline and DI.
- Routes: `/` homepage, `/{guid}` event details, `/{guid}/beers|tasters|scores`, `/{guid}/results` hub plus `/{guid}/results/{bestbeers|controversial|deviant|similar|strongbeers|cheapalcohol|oldmanbeers}`; auth endpoints `GET /auth/me`, `POST /auth/session`, `POST /auth/logout`; taster scoring `GET|POST /score/{token}` (`?registered=sent|failed` shows the signup confirmation); public taster signup `GET|POST /{guid}/join` (only in `Setup`; a duplicate email resends the existing link without showing it; success emails the link and redirects with 303 to the scoring page); admin dashboard `GET /{guid}/admin`, `GET /{guid}/admin/signup-qr` (large signup QR for a projector), `GET /{guid}/admin/taster-qr?name={name}` (large QR code of one taster's scoring link, exact name match, 404 for an unknown name), `POST /{guid}/admin/state|score|send-links|send-results|send-test|taster|add-taster|remove-taster|event|beer|add-beer|remove-beer` (event saves description/date in every state and, for global admins only, the event admin email — an event admin posting a changed `adminEmail` gets `adminlocked`; beer edits details in `Setup`/`Scoring`/`Closed`; add-beer and remove-beer only in `Setup`, remove with a confirm step; event redirects to `/{guid}?notice=…`, successful beer saves to `/{guid}/beers?notice=…#beer-{id}`, invalid beer input re-renders the Beers page with 422 and the row still in edit/add mode with the entered values; taster edits name/email/birth year until `Presented`; add-taster (email/birth year optional, new token, no email sent) and remove-taster only in `Setup`, remove with a confirm step; the taster endpoints redirect to `/{guid}/tasters?notice=…#taster-{index}` and re-render the Tasters page with 422 on invalid input; state commands `open|finish|reopen|present|unpresent`; send-links emails tasters their scoring link, only in `Setup`/`Scoring`, and redirects to `/{guid}/tasters?notice=…` (`#taster-{index}` for one taster, `#send-links` for all; the send-to-all confirm step is shown on the Tasters page); send-results emails the results link to every taster with an email, only in `Presented`, and records `ResultsSent`; send-test sends it to the admin only, in `Closed`/`Presented`; sending to all needs a confirm step).
- Results visibility: the results hub, `/{guid}/results/*` and `/{guid}/scores` are wrapped in `requireResultsVisible` (403 "not available yet" for non-admins until `Presented`, `Cache-Control: no-store`).
- Signup page (`SignupView.fs`) also uses `ScoringLayout.fs` and sets the same no-leak headers.
- Scoring page (`ScoringView.fs`) uses its own `ScoringLayout.fs` (no third-party scripts, no-referrer, inline CSS, works without JS) because its URL contains a secret token; responses set `Referrer-Policy`, `X-Robots-Tag` and `Cache-Control: no-store`.
- Admin is per event: a global admin (`BeerTaste:AdminEmails`) or the event's assigned admin (`AdminEmail`), decided by `EventAdmins.roleFor` via `adminRole ctx beerTaste` in `Program.fs`. Admin pages are wrapped in `requireAdmin storage guid (fun user role beerTaste -> …)`: not a GUID → 404, not logged in → 401, unknown event → 404, no role → 403. It reads the event from storage (not the cache), so a revoked event admin loses access on the next request. Admin POSTs go through `adminPost`/`adminPostAs` (adds anti-forgery). The event Home page (`BeerTasteView`), Beers page (`BeersView`) and Tasters page (`TastersView`) render edit forms only for admins of the event (`Layout.AdminForms`, `Cache-Control: no-store`); the dashboard links to all three and has no taster links or taster editing (it keeps the signup QR code). The Tasters page shows admins of the event the taster links in every state: per row a copy icon (`Icons.copyButton` + `wwwroot/js/copy.js`, class `js-only`, hidden without JS; the URL is never shown as text), a QR icon to `taster-qr` and, in `Setup`/`Scoring` with email configured and an email address, an email icon posting to send-links; below the table "Send links by email to all tasters" (`#send-links`). `TastersView.view` gets `links: TasterLinks option` (`BaseUrl`, `EmailEnabled`, `ConfirmSendAll`), `TastersView.canSendLinks` holds the state rule. The Beers page edits in the table itself: `BeersView.BeerRowMode` (`Viewing | Editing | Adding | ConfirmingRemove`) is chosen by `?edit={id}`, `?remove={id}` or `?add=1` (in that order, resolved by `beerRowMode`), and falls back to `Viewing` unless the viewer is admin for the event, the state allows the action (`BeerEdits`) and the beer exists. The edit/add row uses one `<form id="beer-form">` in its last cell and `form="beer-form"` on the cell inputs (works without JS). The Tasters page works the same way with `TastersView.TasterRowMode` (`?edit={name}`, `?remove={name}`, `?add=1`, URL-escaped names, resolved by `tasterRowMode`, gated by `TasterEdits`; `<form id="taster-form">`; row ids `taster-{index}` by position, `new-taster` for the add row); read-only rows always show masked emails, only the edit row has the full address. Icon links/buttons come from `templates/Icons.fs` (inline SVG, `aria-label` + `title` on the control); editable-table styles (class `.edit-table`, used by both tables) are in `wwwroot/main.css`. Notice codes are mapped by `noticeText` (several codes may be comma-separated). QR codes are rendered server-side as SVG with QRCoder (`QrCode.fs`).
- Templates live in `templates/` (module `BeerTaste.Web.Templates.*`) as Oxpecker.ViewEngine functions; every page takes a `Layout.PageContext` (`Firebase` config for the login widget and `AdminRole: AdminRole option` for the event shown; `Layout.isAdmin page` shows the "Admin" link in the top navigation). Handlers get it from `pageContext ctx (beerTaste: BeerTaste option)` (or `eventPageContext dc guid ctx`, using the cached event) in `Program.fs`, which reads the `PageSettings` singleton (Firebase config + `BeerTaste:AdminEmails`) and the current user; the homepage passes `None` (only global admins get a role). `requireAdmin` and `requireResultsVisible` use the same per-event check. New result pages must also be added to the `ResultPage` DU / `allPages` in `Navigation.fs`.
- Auth flow: client signs in with Firebase → posts ID token to `/auth/session` → server verifies it (`FirebaseAuth.fs`, FirebaseAdmin), gets/creates a `User`, creates a `Session` and sets an HttpOnly `session` cookie. `AuthMiddleware.sessionAuthMiddleware` resolves the cookie on each request; handlers use `getCurrentUser ctx`.
- Anti-forgery is enabled: forms that POST must include `FormHelpers.antiforgeryInput ctx` and handlers call `validateAntiforgery`.
- Localization: all UI text goes through the `Translations` record in `Localization.fs` (English + Norwegian); language from `beertaste-language` cookie, then `Accept-Language`. Add strings for both languages.

### Configuration

Read from user secrets (ID `beertaste-5f8f1d6d-b9a5-4e4a-b0d0-3c3c52e6c6c2`, shared by Console and Web) and environment variables (`BeerTaste__...`):

- `BeerTaste:TableStorageConnectionString` (required, both apps)
- `BeerTaste:FilesFolder`, `BeerTaste:ResultsBaseUrl` (Console; the base URL is only used to print the admin dashboard link)
- `BeerTaste:Smtp:{Server,Port,Username,Password,FromEmail,FromName}` (Web; Azure: `BeerTaste__Smtp__Server` etc.; without it the dashboard cannot email taster links or results)
- `BeerTaste:Firebase:{ApiKey,AuthDomain,ProjectId,ServiceAccountKeyPath}` (Web; `ProjectId` required at startup)
- `BeerTaste:AdminEmails` (Web; array `AdminEmails:0`, `:1`, … or a comma-separated string; missing = nobody is a global admin; event admins are assigned per event on its Home page). Example: `dotnet user-secrets set "BeerTaste:AdminEmails:0" "admin@example.com" --project BeerTaste.Web`. Azure: `BeerTaste__AdminEmails__0`.

## Code Conventions

- Fantomas-enforced style from `.editorconfig`: Stroustrup brackets, 120-char lines, **CRLF line endings** for all text files.
- Prefer `Option` over nulls (`Option.ofObj` at .NET boundaries), DUs for state, records for domain data, `|>` pipelines, and `_.Property` lambda shorthand (e.g. `List.sortBy _.BeerId`).
- PascalCase for types/modules/properties, camelCase for functions and values; use the domain terms BeerTaste, Taster, Score.
- `.github/copilot-instructions.md` mirrors these rules for Copilot; keep the two in sync.
