# GitHub Copilot Instructions for BeerTaste

This document provides guidance to GitHub Copilot when working with the BeerTaste repository.

## Project Context

BeerTaste is an F# data analysis system for beer tasting events. It uses:

- **F# with .NET 11.0** - Primary language and runtime
- **Azure Table Storage** - Data persistence
- **EPPlus** - Excel file operations
- **Spectre.Console** - CLI interactions
- **Oxpecker** - F# web framework
- **FSharp.Stats** - Statistical analysis

## Architecture Overview

### Three-Layer Architecture

1. **BeerTaste.Common** (Shared Library)
   - Domain models (Beer, Taster, Score, BeerTaste)
   - Azure Table Storage operations
   - Statistical analysis functions
   - NO UI dependencies

2. **BeerTaste.Console** (Console Application)
   - Excel I/O using EPPlus (EXCLUSIVE to Console)
   - User interaction using Spectre.Console (EXCLUSIVE to Console)
   - Delegates all Azure operations to Common

3. **BeerTaste.Web** (Web Application)
   - Results presentation using Oxpecker framework
   - ASP.NET Core hosting (EXCLUSIVE to Web)
   - Delegates all Azure operations to Common

### Critical Dependency Rules

**When adding code or features, ALWAYS follow these rules:**

| What                                | Goes Where             | Why                    |
| ----------------------------------- | ---------------------- | ---------------------- |
| Excel operations (EPPlus)           | BeerTaste.Console ONLY | Separation of concerns |
| CLI interactions (Spectre.Console)  | BeerTaste.Console ONLY | Separation of concerns |
| Web hosting (ASP.NET Core/Oxpecker) | BeerTaste.Web ONLY     | Separation of concerns |
| Azure Table Storage operations      | BeerTaste.Common ONLY  | Single source of truth |
| Domain models                       | BeerTaste.Common       | Shared across projects |
| Statistical analysis                | BeerTaste.Common       | Shared across projects |

## F# Code Patterns

### 1. Option Types (Preferred over null)

```fsharp
// GOOD - Use Option<'T>
let findBeer (beerId: int) : Beer option =
    beers |> List.tryFind (fun b -> b.Id = beerId)

// BAD - Don't use null
let findBeer (beerId: int) : Beer =
    beers |> List.find (fun b -> b.Id = beerId)  // throws if not found
```

### 2. Computation Expressions

```fsharp
// Use option { } for clean workflows
let processEvent shortName =
    option {
        let! setup = getConsoleSetup shortName
        let! beerTaste = setupBeerTaste setup
        let! beers = verifyBeers setup beerTaste
        let! tasters = verifyTasters setup beerTaste
        return! verifyScores setup beerTaste beers tasters
    }
```

### 3. Pattern Matching

```fsharp
// Use pattern matching for control flow
match state with
| DoesNotExist -> createSchema()
| ExistsWithoutScores -> promptForScores()
| ExistsWithScores -> validateScores()
| ExistsAndComplete -> showResults()
```

### 4. Piping and Composition

```fsharp
// Use |> operator for data transformation
beers
|> List.filter (fun b -> b.ABV > 5.0)
|> List.sortBy _.Name
|> List.map _.Id

// Use _.Property shorthand for property access in lambdas
tasters |> List.sortBy _.BirthYear
```

### 5. Record Types for Data

```fsharp
// Immutable records for domain models
type Beer = {
    Id: int
    Name: string
    BeerType: string
    ABV: float
    Price: float option  // Use Option for nullable fields
}
```

### 6. Discriminated Unions for State

```fsharp
// Model state with DUs
type ScoresSchemaState =
    | DoesNotExist
    | ExistsWithoutScores
    | ExistsWithScores
    | ExistsAndComplete
```

## Naming Conventions

- **PascalCase**: Types, Modules, Properties (`Beer`, `BeerEntity`, `TableStorage`)
- **camelCase**: Functions, Parameters, Local Bindings (`readBeers`, `shortName`, `excelFilePath`)
- **Descriptive**: Function names describe actions (`verifyBeers`, `setupBeerTaste`, `deleteBeersForBeerTaste`)
- **Domain Language**: Use business terms (BeerTaste, Tasters, Scores, not GenericEvent, Users, Data)

## Module Organization

Each `.fs` file is a module with `module BeerTaste.ProjectName.ModuleName` declaration:

```fsharp
module BeerTaste.Console.Beers

open System
open OfficeOpenXml
open BeerTaste.Common

// Types, functions, etc.
```

### Module Compilation Order (Important!)

F# requires dependencies to be compiled before dependents. The order in `.fsproj` matters:

```xml
<ItemGroup>
    <Compile Include="Configuration.fs" />  <!-- No dependencies -->
    <Compile Include="Beers.fs" />          <!-- Uses Configuration -->
    <Compile Include="Tasters.fs" />        <!-- Uses Configuration -->
    <Compile Include="Scores.fs" />         <!-- Uses Beers, Tasters -->
    <Compile Include="Workflow.fs" />       <!-- Uses all above -->
    <Compile Include="Program.fs" />        <!-- Entry point -->
</ItemGroup>
```

## Common Patterns

### 1. Excel I/O (Console Only)

```fsharp
// Always use 'use' for ExcelPackage disposal
let readBeers (filePath: string) =
    use package = new ExcelPackage(FileInfo(filePath))
    let worksheet = package.Workbook.Worksheets["Beers"]

    // Read data...
    beers

// Handle Norwegian decimal format
let norwegianToFloat (value: string) =
    value.Replace(",", ".") |> float
```

### 2. Azure Table Storage (Common Only)

```fsharp
// Use TableEntity with conversion functions
let entityToScore (entity: TableEntity) : Score option =
    option {
        let! beerId = entity.GetInt32("BeerId")
        let! tasterName = entity.GetString("TasterName")
        let scoreValue = entity.GetInt32("ScoreValue")
        return {
            BeerId = beerId
            TasterName = tasterName
            ScoreValue = scoreValue
        }
    }

// Delete before bulk insert pattern
let addBeers (tableClient: TableClient) (beerTasteGuid: Guid) (beers: Beer list) =
    deleteBeersForBeerTaste tableClient beerTasteGuid

    beers
    |> List.map (fun beer -> beerToEntity beerTasteGuid beer)
    |> List.iter (fun entity -> tableClient.UpsertEntity(entity))
```

### 3. User Interaction (Console Only)

```fsharp
// Use Spectre.Console with markup
let promptForDescription () =
    AnsiConsole.Ask<string>("[yellow]Enter description:[/]")

let confirmAction message =
    AnsiConsole.Confirm($"[green]{message}[/]")
```

### 4. Statistical Analysis (Common)

```fsharp
// Convert int scores to float for calculations
let beerAverages (scores: Score list) =
    scores
    |> List.choose (fun s -> s.ScoreValue |> Option.map float)
    |> List.groupBy _.BeerId
    |> List.map (fun (beerId, beerScores) ->
        let avg = beerScores |> List.averageBy (fun s -> s.ScoreValue |> Option.get |> float)
        beerId, avg)
```

## Error Handling

### Use Option Types

```fsharp
// Return None for expected failures
let getConsoleSetup shortName : ConsoleSetup option =
    try
        let connectionString = config["BeerTaste:TableStorageConnectionString"]
        if String.IsNullOrEmpty(connectionString) then
            AnsiConsole.MarkupLine("[red]Error: Connection string not found[/]")
            None
        else
            Some { /* setup data */ }
    with ex ->
        AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]")
        None
```

### Fail Fast

```fsharp
// Return early with clear error messages
let validateBeers beers =
    if List.isEmpty beers then
        AnsiConsole.MarkupLine("[red]Error: No beers found[/]")
        None
    else
        Some beers
```

## Configuration

### User Secrets (Console)

```fsharp
// Access via IConfiguration
let config =
    ConfigurationBuilder()
        .AddUserSecrets<Program>()
        .AddEnvironmentVariables()
        .Build()

let connectionString = config["BeerTaste:TableStorageConnectionString"]
let filesFolder = config["BeerTaste:FilesFolder"] ?? "./BeerTastes"
```

### EPPlus License (Console Program.fs)

```fsharp
// ALWAYS set license at startup
ExcelPackage.License.SetNonCommercialPersonal("Alf Kåre Lefdal")
```

## Testing Approach

No formal unit tests. Validation through:

1. Script execution (`dotnet fsi scripts/BeerTaste.Report.fsx`)
2. Console application workflows
3. Report inspection for correctness

## Locale Considerations

- **Norwegian decimal format**: Comma separator (5,5 instead of 5.5)
- **Handling**: Use `norwegianToFloat` helper function
- **Score input**: Accept both `-` and empty as zero/missing

```fsharp
let norwegianToFloat (value: string) =
    value.Replace(",", ".") |> float

let parseScore (value: string) =
    match value.Trim() with
    | "" | "-" -> None
    | v -> v |> norwegianToFloat |> int |> Some
```

## When Adding New Features

1. **Determine project placement**:
   - Domain logic → BeerTaste.Common
   - Excel operations → BeerTaste.Console
   - Web UI → BeerTaste.Web

2. **Check dependencies**:
   - Don't add Excel/CLI deps to Common or Web
   - Don't add Web deps to Common or Console
   - Don't add Azure ops to Console or Web

3. **Follow compilation order**:
   - Add new .fs files in correct order in .fsproj
   - Dependencies must be compiled before dependents

4. **Use existing patterns**:
   - Option types for nullable values
   - Pattern matching for control flow
   - Piping for transformations
   - Computation expressions for workflows

5. **Maintain module cohesion**:
   - Keep related types and functions together
   - Single responsibility per module
   - Clear, descriptive names

## Web Application Specifics

### Oxpecker HTML Templates

```fsharp
// Use ViewEngine for HTML generation
let layout (title: string) (content: HtmlElement) =
    html() {
        head() {
            title(title)
            style() { rawText "/* CSS */" }
        }
        body() {
            content
        }
    }
```

### Routes Pattern

```fsharp
// Routes follow /{beerTasteGuid}/results/...
endpoints [
    route $"/{beerTasteGuid}/results" resultsIndex
    route $"/{beerTasteGuid}/results/best-beers" bestBeers
    route $"/{beerTasteGuid}/results/controversial" controversial
]
```

## Scripts (.fsx Files)

### Inline NuGet References

```fsharp
#r "nuget: EPPlus, 8.2.1"
#r "nuget: FSharp.Stats, 0.4.0"

// Load other scripts
#load "BeerTaste.Common.fsx"
```

### REPL-Friendly

Scripts are designed for interactive development in F# Interactive (FSI):

```bash
cd scripts
dotnet fsi BeerTaste.Report.fsx
```

## Common Pitfalls to Avoid

❌ **Don't**: Add EPPlus references to BeerTaste.Common or BeerTaste.Web  
✅ **Do**: Keep Excel operations in BeerTaste.Console

❌ **Don't**: Add Azure Table Storage operations to Console or Web  
✅ **Do**: Use BeerTaste.Common for all Azure operations

❌ **Don't**: Use null for missing values  
✅ **Do**: Use Option<'T> types

❌ **Don't**: Ignore module compilation order  
✅ **Do**: Maintain correct order in .fsproj ItemGroup

❌ **Don't**: Use mutable state unnecessarily  
✅ **Do**: Use immutable records and functional transformations

## Quick Reference: Where Things Go

| Feature               | Project | Module                        | Reason                               |
| --------------------- | ------- | ----------------------------- | ------------------------------------ |
| New domain type       | Common  | Beers.fs/Tasters.fs/etc       | Shared across projects               |
| Excel read/write      | Console | Beers.fs/Tasters.fs/Scores.fs | EPPlus exclusive to Console          |
| Azure CRUD            | Common  | Beers.fs/Tasters.fs/etc       | Single source of truth               |
| User prompt           | Console | Workflow.fs                   | Spectre.Console exclusive to Console |
| Statistical function  | Common  | Results.fs                    | Shared analysis logic                |
| Web page template     | Web     | templates/\*.fs               | Oxpecker exclusive to Web            |
| Configuration loading | Console | Configuration.fs              | Console-specific setup               |

## Taster Signup and Editing (Web)

- Public signup: `GET|POST /{guid}/join` (`SignupView.fs` on `ScoringLayout`, no JS needed, anti-forgery). Only open in `Setup`. A duplicate email resends the existing scoring link by email and never shows it; a taken name (case-insensitive) is refused. Success emails the link and redirects (303) to `/score/{token}?registered=sent|failed`.
- Admin dashboard: starts with the lifecycle stepper (`AdminView.lifecycle`: the four states as done/current/upcoming steps, back and forward buttons from `ScoringState.backward`/`forward`, which are tested against `ScoringState.transition`) and a "What now?" panel for the current state; then signup, results email and the score matrix (`#scores`, not shown in `Setup`). Signup section in `Setup` (QR code, copyable link, large view at `GET /{guid}/admin/signup-qr`); it has no taster links and does not edit tasters, but links to the Tasters page ("Tasters and links").
- Taster links live on the Tasters page, for admins of the event only, in every state: per row a copy icon (`Icons.copyButton`, `wwwroot/js/copy.js`, class `js-only` = hidden without JS; the URL is never shown), a QR icon to `GET /{guid}/admin/taster-qr?name={name}` (large QR code, admin only, exact name match, 404 for an unknown name, `no-store`/`no-referrer`) and, in `Setup`/`Scoring` with email configured and an email address, an email icon posting to `POST /{guid}/admin/send-links`. Below the table "Send links by email to all tasters" (block `#send-links`) with a confirm step on the Tasters page. `TastersView.view` gets `links: TasterLinks option` (`BaseUrl`, `EmailEnabled`, `ConfirmSendAll`); `TastersView.canSendLinks` holds the state rule. send-links redirects to `/{guid}/tasters?notice=…` (`#taster-{index}` for one taster, `#send-links` for all).
- Tasters page (`/{guid}/tasters`, `TastersView.fs`): admins of the event edit tasters in the table, like the Beers page. `TastersView.TasterRowMode` (`Viewing | Editing | Adding | ConfirmingRemove`) is chosen by `?edit={name}`, `?remove={name}` or `?add=1` (URL-escaped names, `tasterRowMode` in `Program.fs`, gated by `TasterEdits.canEdit`/`canAddOrRemove`). `POST /{guid}/admin/taster` edits name/email/birth year in `Setup`/`Scoring`/`Closed`; `POST /{guid}/admin/add-taster` adds a taster in `Setup` (email and birth year optional, email unique, new token, no email sent); `POST /{guid}/admin/remove-taster` removes a taster in `Setup` after a confirm step in the row. Invalid input re-renders the page with 422 and the row still in edit/add mode; successes redirect to `?notice=…#taster-{index}`. Read-only rows always show masked emails.
- Common: pure validation `Tasters.validateSignup`/`validateDetails`/`nameTaken`/`findByEmail`, and for the Tasters page `Tasters.validateAdminEdit`/`validateAdminAdd` (`TasterAdminError = Field of TasterFieldError | NameAlreadyTaken | EmailAlreadyUsed`); storage `Tasters.addTaster`, `Tasters.removeTaster`, `TasterUpdates.updateTaster` (a rename keeps the token and moves the scores via `Scores.renamePlan`/`moveScores`); state rules `TasterEdits.canEdit`/`canAddOrRemove`.
- **Warning:** the Console Tasters push replaces all tasters, including those who signed up on the web.

## Event Admins, Event Details and Beer Editing (Web)

- Admin is per event. A **global admin** has a verified email in `BeerTaste:AdminEmails` (admin for every event); the **event admin** has a verified email equal to the event's `AdminEmail` property on the `beertaste` row (trimmed, case-insensitive; that event only). Decided by the pure `EventAdmins.roleFor globalAdmins eventAdminEmail user : AdminRole option` (`GlobalAdmin | EventAdmin`); only `GlobalAdmin` may assign the event admin (`EventAdmins.canAssignAdmin`). Users without a verified email are never admin.
- Web: `Layout.PageContext.AdminRole: AdminRole option` (use `Layout.isAdmin page`), built by `pageContext ctx (beerTaste: BeerTaste option)` / `eventPageContext dc guid ctx`; the homepage passes `None`. `requireAdmin storage guid (fun user role beerTaste -> …)` reads the event from storage (revocation takes effect on the next request): not a GUID → 404, not logged in → 401, unknown event → 404, no role → 403. `requireResultsVisible` uses the same per-event role. `Layout.PageContext.ScoringState: ScoringState option` (the event's state, `None` without an event) decides the top navigation's Scores and Results links via the pure `MenuLinks.showScores`/`showResults isAdmin state` in `ScoringState.fs` (admins: Scores from `Scoring`, Results from `Closed`; others: both only in `Presented`, matching `ResultsVisibility.canSee`); direct URLs are unaffected.
- Event Home page (`/{guid}`, `BeerTasteView.fs`): admins of the event get a form for description and date (every state); global admins also edit the event admin email, the event admin sees it read-only. `POST /{guid}/admin/event` → `BeerTasteStorage.validateDetails` (description ≤ 200 chars, date `yyyy-MM-dd`), `Tasters.validateEmail`, `BeerTasteStorage.updateDetails` and `setAdminEmail` (merge updates; a cleared assignment is stored as `""`). A changed `adminEmail` from an event admin is refused (`adminlocked`). The short name is never editable.
- Beers page (`/{guid}/beers`, `BeersView.fs`): admins of the event edit beer details in `Setup`/`Scoring`/`Closed` (`BeerEdits.canEdit`, `POST /{guid}/admin/beer`), and add or remove beers only in `Setup` (`BeerEdits.canAddOrRemove`, `POST /{guid}/admin/add-beer`, `POST /{guid}/admin/remove-beer` with a confirm step). Beer ids never change; a new beer gets `Beers.nextBeerId` (highest + 1).
- Beers page edit modes: editing happens in the table itself. `BeersView.BeerRowMode` (`Viewing | Editing | Adding | ConfirmingRemove`) is chosen by `?edit={id}`, `?remove={id}` or `?add=1` (in that order, `beerRowMode` in `Program.fs`) and falls back to `Viewing` unless the viewer is admin for the event, the state allows the action and the beer exists. The edit/add row puts one `<form id="beer-form">` in its last cell; the cell inputs use `form="beer-form"` and `aria-label` (works without JS). Invalid input re-renders the page with 422 and the row still in edit/add mode with the entered values (`aria-invalid`, error row with `role="alert"`); successful saves redirect to `?notice=…#beer-{id}`. Icons come from `templates/Icons.fs` (inline SVG; `iconLink`/`iconButton` put `aria-label` and `title` on the control); styles in `wwwroot/main.css` (class `.edit-table`, shared with the Tasters page).
- Common: `Beers.validateBeer id input` (`BeerInput` → `Result<Beer, BeerFieldError list>`, every error collected), `Beers.parseDecimal` (comma or period), `Beers.addBeer` (409 → `BeerIdTaken`, the handler retries once), `Beers.updateBeer` (404 → `BeerNotFound`), `Beers.removeBeer`.
- Edit forms are rendered only for admins of the event (`Layout.AdminForms`, responses `Cache-Control: no-store`); writes call `dc.Invalidate guid` and redirect (303) with `?notice=` codes (except invalid beer input, see above) (several may be comma-separated) mapped by `noticeText` in `Program.fs`. The admin dashboard links to both pages.
- **Warning:** the Console Beers push in `Setup` replaces all beers, including beers added or edited on the web.

## Creating Events, Opening Scoring and Admin Emails (Web)

- Homepage (`/`, `Homepage.fs`, `HomepageModel = Visitor | NoVerifiedEmail | SignedIn of events * CreateEventForm`, `Cache-Control: no-store`): not logged in → "Log in to create your event"; logged in without a verified email → a message that one is needed; otherwise "Your events" (pure `EventAdmins.isListed globalAdmins eventAdminEmail user`: events the user is the event admin of, plus for a global admin the events without an event admin — not those assigned to others; newest date first, then short name; links to `/{guid}` and `/{guid}/admin`) and a create form (short name, description, date; default date today; works without JS, anti-forgery). Events are read from storage with `BeerTasteStorage.fetchAllBeerTastes` (not the cache).
- `POST /events` (`postCreateEvent`): bad anti-forgery → 400, not logged in → 401, no verified email → 403, invalid input → 422 with the homepage form, entered values and every error; success → `BeerTasteStorage.addBeerTaste table shortName description date (Some email)` (event in `Setup`, creator = event admin) and 303 to `/{guid}/admin?notice=created`. The Console calls `addBeerTaste … None`.
- Common: pure `BeerTasteStorage.validateNewEvent existingShortNames shortName description dateText : Result<string * string * DateOnly, NewEventError list>` — short name trimmed, 2–40 chars of `A–Z a–z 0–9 - _`, unique case-insensitively; description/date as `validateDetails`; every error collected. `NewEventError` is `[<RequireQualifiedAccess>]` (`ShortNameMissing | ShortNameInvalid | ShortNameTaken | DescriptionTooLong | DateInvalid`).
- Opening scoring needs at least two beers and two tasters: pure `OpenScoring.missingRequirements beerCount tasterCount : OpenRequirement list` (`NeedsTwoBeers | NeedsTwoTasters`, `MinBeers`/`MinTasters` = 2) in `ScoringState.fs`. `postAdminState` redirects with `missingbeers`/`missingtasters` (comma-separated when both); the dashboard shows the same texts in its "What now?" panel in `Setup`.
- Admin emails (scoring links and results, also the test email) end with a sender line `Translations.SentBy` ("Sent by Name (email)." / "Sent by email.") from the pure `Email.adminSender name email : AdminSender` (`Named | EmailOnly`; blank name → `EmailOnly`) and set `EmailMessage.ReplyTo` to the admin; From stays the configured SMTP sender. `ScoringLinkEmailBody`/`ResultsEmailBody` take the sender line as a last `string option` argument. The signup email has no sender line and `ReplyTo = None`.

## Code Formatting

All F# code uses:

- **Stroustrup brace style**
- **120 character line width**
- **Enforced by Fantomas + EditorConfig**

Run before committing:

```bash
./Format.ps1
```

If the only files changed are under `openspec/` (proposals, designs, specs, tasks), do not build, test or format.

## Continuous Integration

`.github/workflows/main_beertaste.yml` runs on push to `main` and on pull requests to `main`: Fantomas check → `dotnet build -c Release` → `dotnet test` → `dotnet publish` of `BeerTaste.Web`. Only runs on `main` (push or manual dispatch) upload the artifact and deploy to the Azure Web App; PR runs stop after publish. Pushes and PRs that only change `openspec/**` do not trigger CI.

## Summary

When working with BeerTaste:

1. **Follow the three-layer architecture** - respect dependency boundaries
2. **Use F# functional patterns** - Option types, pattern matching, piping
3. **Keep modules focused** - single responsibility, clear names
4. **Respect compilation order** - dependencies before dependents
5. **Use appropriate tools per project** - EPPlus in Console, Oxpecker in Web, Azure in Common

Happy coding with GitHub Copilot! 🍺
