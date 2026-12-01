# BeerTaste 🍺

An F# system for running beer tasting events. Beers and tasters are prepared in Excel, tasters score the beers on their own phones, and the admin runs the tasting from a web dashboard: opening and finishing scoring, presenting the results and emailing them to the participants. The results include best-rated beers, most controversial beers, taster similarity and preference correlations.

## Features

- **Event setup**: beers and tasters are entered in an Excel workbook and pushed to Azure Table Storage with the console app
- **Scoring on the phone**: every taster gets a personal, secret link (and QR code) to a mobile-first scoring page. No login needed, works without JavaScript, built for impaired dexterity and vision
- **Admin dashboard** (`/{event}/admin`, Google login): open, finish, reopen and present the tasting, follow each taster's progress, correct scores, hand out links by QR code, copy or email
- **Results release**: results and the score table stay hidden from everyone but admins until the admin marks the results as presented
- **Email**: send tasters their scoring link, and send the results to every taster after presenting (SMTP, plain text plus HTML so links are clickable in Outlook)
- **Statistical analysis**:
  - Best-rated beers by average score
  - Most controversial beers by standard deviation
  - Taster similarity analysis using Pearson correlations
  - Preference correlations with ABV and price per ABV
  - Age-correlated beer preferences (old man beers)
  - Deviant tasters (least similar to group average)
- **Internationalization**: English and Norwegian, with a language selector
- **Azure**: data in Azure Table Storage, web app deployed to Azure App Service

## Running a Tasting

1. **Setup**: run the console app for the event. It creates the event and an Excel workbook from the template; fill in the `Beers` and `Tasters` sheets and run it again to push them. The console prints the link to the admin dashboard.
2. **Hand out links**: on the dashboard, tasters scan their QR code, or get their link copied or emailed.
3. **Scoring**: "Open scoring". Tasters score each beer from 1 to 10 on their phone; the dashboard shows progress and lets the admin correct scores.
4. **Closed**: "Finish scoring" (asks for confirmation when scores are missing). Results are visible to admins only, so the admin can prepare the presentation. "Send test email to me" checks the results email.
5. **Presented**: "Mark as presented" makes the results public and enables "Send results email". "Back to closed" hides them again.

Beers and tasters can only be changed while the event is in Setup. Admins see an "Admin" link to the dashboard on every event page.

## Quick Start

### Prerequisites

- .NET 11.0 SDK or later
- Azure Storage Account (or [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) for local development)
- A Firebase project with Google sign-in (for the admin dashboard)
- An SMTP server (optional, for email)
- Excel for data entry (optional - can use other tools to edit .xlsx files)

### Setup

1. Clone the repository:
   ```bash
   git clone https://github.com/aklefdal/BeerTaste.git
   cd BeerTaste
   ```

2. Build the projects:
   ```bash
   dotnet build
   ```

3. Configure the required settings (user secrets are shared by the console and web apps, see [Configuration](#configuration)):
   ```bash
   dotnet user-secrets set "BeerTaste:TableStorageConnectionString" "<connection-string>" --project BeerTaste.Web
   dotnet user-secrets set "BeerTaste:Firebase:ProjectId" "<your-project-id>" --project BeerTaste.Web
   dotnet user-secrets set "BeerTaste:AdminEmails:0" "<your-google-email>" --project BeerTaste.Web
   ```

4. Set up an event with the console application:
   ```bash
   dotnet run --project BeerTaste.Console/BeerTaste.Console.fsproj -- <event-short-name>
   ```

5. Run the web application:
   ```bash
   dotnet run --project BeerTaste.Web/BeerTaste.Web.fsproj
   ```
   Navigate to `http://localhost:5000`

## Project Structure

```
BeerTaste/
├── BeerTaste.Common/          # Shared library (domain, Azure Table Storage, statistics, email)
├── BeerTaste.Console/         # Console app for event setup (Excel -> Azure)
├── BeerTaste.Web/             # Web app: scoring, admin dashboard, results
├── BeerTaste.Tests/           # xUnit tests for BeerTaste.Common
├── openspec/                  # Specs and planned changes (OpenSpec)
└── scripts/                   # Legacy F# scripts for custom analysis
```

### BeerTaste.Common

Shared class library containing:
- Domain models (Beer, Taster, Score, BeerTaste event, User, Session)
- The event lifecycle (Setup → Scoring → Closed → Presented) and the rules for who may write scores and see results
- Azure Table Storage operations (7 tables: beertaste, beers, tasters, tastertokens, scores, users, sessions)
- Email via SMTP (MailKit)
- Statistical analysis functions (correlations, averages, standard deviations, age analysis)
- No UI dependencies - pure business logic

### BeerTaste.Console

Console application for event setup:
- Creates the event and its Excel workbook from the `BeerTaste.xlsx` template
- Reads and verifies the Beers and Tasters sheets and pushes them to Azure while the event is in Setup (tasters keep their scoring links when pushed again)
- Generates the printable `TastersSchema` sheet
- Interactive prompts using Spectre.Console
- Never reads or writes scores and sends no email: scoring, results and email are done on the web

### BeerTaste.Web

ASP.NET Core web application with the Oxpecker framework:
- **Taster scoring page** (`/score/{token}`): one beer per screen, large buttons, no login, no third-party scripts
- **Admin dashboard** (`/{event}/admin`): lifecycle buttons, score matrix with editing, taster links with QR codes, emailing links and results
- **Results**: 7 statistical analysis pages
  - Best Beers (★), Most Controversial (⚡), Most Deviant Tasters (😈)
  - Most Similar Tasters (❤), Strong Beer Preference (😵)
  - Cheap Alcohol Preference (💰), Old Man Beers (👴)
- **Data views**: event details, beers, tasters and the score table
- **Login**: Google sign-in with Firebase, verified on the server, which creates a session cookie
- English/Norwegian translations, language from a cookie or the Accept-Language header
- Black and white responsive theme with Noto Color Emoji font

See [BeerTaste.Web/README.md](BeerTaste.Web/README.md) for the web app's configuration and routes.

### Scripts

Legacy F# scripts (.fsx files) that read the Excel files directly:
- `BeerTaste.Common.fsx` - Data models and Excel parsing
- `BeerTaste.Preparations.fsx` - Template generation
- `BeerTaste.Results.fsx` - Statistical analysis
- `BeerTaste.Report.fsx` - Markdown/PDF report generation

## Essential Commands

### Building and Running

```bash
# Build all projects
dotnet build

# Run the tests
dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj

# Run console app (requires event short name)
dotnet run --project BeerTaste.Console/BeerTaste.Console.fsproj -- myevent

# Run web app
dotnet run --project BeerTaste.Web/BeerTaste.Web.fsproj

# Execute F# scripts (from scripts directory)
cd scripts
dotnet fsi BeerTaste.Preparations.fsx
dotnet fsi BeerTaste.Report.fsx
```

### Code Formatting

```bash
# Format all F# files
./Format.ps1

# Check formatting (CI)
./Check-Format.ps1
```

## Architecture Principles

### Clean Architecture

- **BeerTaste.Common**: Domain logic and data access (no UI dependencies)
- **BeerTaste.Console**: Console UI (EPPlus, Spectre.Console exclusive)
- **BeerTaste.Web**: Web UI (ASP.NET Core, Oxpecker, FirebaseAdmin exclusive)

### Dependency Rules

| Project | Can Reference | Cannot Reference |
|---------|---------------|------------------|
| **Common** | Core .NET, Azure.Data.Tables, FSharp.Stats, MailKit | EPPlus, Spectre.Console, ASP.NET Core |
| **Console** | Common, EPPlus, Spectre.Console | ASP.NET Core, Oxpecker |
| **Web** | Common, ASP.NET Core, Oxpecker, FirebaseAdmin, QRCoder | EPPlus, Spectre.Console |

### F# Functional Patterns

- **Option types** for nullable values (`Option<'T>`)
- **Computation expressions** for clean workflows (`option { }`)
- **Pattern matching** for control flow
- **Discriminated unions** for state modeling (e.g. the event lifecycle)
- **Immutable records** for data
- **Function composition** with `|>` operator
- **Underscore shorthand** for property access (`_.Property`)

## Data Model

### Beer Catalog (Excel "Beers" worksheet)

- Id, Name, BeerType, Origin, Producer
- ABV (alcohol by volume), Volume, Price, Packaging
- Norwegian decimal format supported (comma separator)
- Computed properties: PricePerLiter, AlcoholPerPrice

### Tasters (Excel "Tasters" worksheet)

- Name (required)
- Email (optional - used for scoring links and the results email)
- BirthYear (optional - used for age correlation analysis)

Each taster gets a secret scoring token, used in their personal link `/score/{token}`.

### Scores

- Entered on the web (by tasters on their phones, or corrected by the admin), stored in Azure
- Integer scores from 1 to 10; a missing score is stored as empty
- An empty score is created for every beer and taster when scoring opens

### Event Lifecycle

| State | Tasters can score | Admin can edit scores | Results public |
|---|---|---|---|
| Setup | no | no | no |
| Scoring | yes | yes | no |
| Closed | no | yes | no |
| Presented | no | no | yes |

Admins can always see the results. Events created before the lifecycle existed are treated as Presented.

## Statistical Analysis

The system computes:

1. **Beer Rankings**: Average scores and standard deviations
2. **Taster Correlations**: Pearson correlation coefficients between tasters
3. **Deviation Analysis**: Tasters most different from group average
4. **ABV Preferences**: Correlation between ratings and alcohol content
5. **Value Analysis**: Correlation between ratings and price per ABV
6. **Age Correlation**: Correlation between beer ratings and taster age (old man beers)

## Configuration

### User Secrets

The console and web apps share the same user secrets, so each value only needs to be set once:

```bash
# Required: Azure Table Storage connection string (both apps)
dotnet user-secrets set "BeerTaste:TableStorageConnectionString" "<connection-string>" --project BeerTaste.Web

# Console: folder for the Excel files (defaults to ./BeerTastes)
dotnet user-secrets set "BeerTaste:FilesFolder" "C:\path\to\data\folder" --project BeerTaste.Web

# Console: web app URL, used to print the admin dashboard link (defaults to https://beertaste.azurewebsites.net)
dotnet user-secrets set "BeerTaste:ResultsBaseUrl" "https://your-app.azurewebsites.net" --project BeerTaste.Web

# Web: Firebase (ProjectId is required; ApiKey and AuthDomain enable the login link)
dotnet user-secrets set "BeerTaste:Firebase:ApiKey" "<your-firebase-api-key>" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Firebase:AuthDomain" "<your-project-id>.firebaseapp.com" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Firebase:ProjectId" "<your-project-id>" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Firebase:ServiceAccountKeyPath" "C:\path\to\service-account.json" --project BeerTaste.Web

# Web: who may use the admin dashboard (verified Google email addresses)
dotnet user-secrets set "BeerTaste:AdminEmails:0" "admin@example.com" --project BeerTaste.Web

# Web, optional: SMTP for emailing scoring links and results
dotnet user-secrets set "BeerTaste:Smtp:Server" "smtp.example.com" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Smtp:Port" "587" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Smtp:Username" "<username>" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Smtp:Password" "<password>" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Smtp:FromEmail" "beertaste@example.com" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:Smtp:FromName" "BeerTaste" --project BeerTaste.Web
```

### Environment Variables

Alternatively, use environment variables (also how settings are given in Azure App Service). Nested keys use double underscores:

```bash
# PowerShell
$env:BeerTaste__TableStorageConnectionString = "<connection-string>"
$env:BeerTaste__FilesFolder = "C:\path\to\data\folder"
$env:BeerTaste__ResultsBaseUrl = "https://your-app.azurewebsites.net"
$env:BeerTaste__Firebase__ApiKey = "<your-firebase-api-key>"
$env:BeerTaste__Firebase__AuthDomain = "<your-project-id>.firebaseapp.com"
$env:BeerTaste__Firebase__ProjectId = "<your-project-id>"
$env:BeerTaste__AdminEmails__0 = "admin@example.com"
$env:BeerTaste__Smtp__Server = "smtp.example.com"
$env:BeerTaste__Smtp__Port = "587"
$env:BeerTaste__Smtp__Username = "<username>"
$env:BeerTaste__Smtp__Password = "<password>"
$env:BeerTaste__Smtp__FromEmail = "beertaste@example.com"
$env:BeerTaste__Smtp__FromName = "BeerTaste"

# Bash
export BeerTaste__TableStorageConnectionString="<connection-string>"
export BeerTaste__FilesFolder="/path/to/data/folder"
export BeerTaste__ResultsBaseUrl="https://your-app.azurewebsites.net"
export BeerTaste__Firebase__ApiKey="<your-firebase-api-key>"
export BeerTaste__Firebase__AuthDomain="<your-project-id>.firebaseapp.com"
export BeerTaste__Firebase__ProjectId="<your-project-id>"
export BeerTaste__AdminEmails__0="admin@example.com"
export BeerTaste__Smtp__Server="smtp.example.com"
export BeerTaste__Smtp__Port="587"
export BeerTaste__Smtp__Username="<username>"
export BeerTaste__Smtp__Password="<password>"
export BeerTaste__Smtp__FromEmail="beertaste@example.com"
export BeerTaste__Smtp__FromName="BeerTaste"
```

### Default Folder

If `FilesFolder` is not configured, defaults to `./BeerTastes` relative to the current directory.

### Admin Access

A user is admin when they are logged in with Google and their **verified** email address is in `BeerTaste:AdminEmails` (an array, or one comma-separated string). If the setting is missing, nobody is admin. Admins can use the dashboard, see results before they are presented, and see the "Admin" link on event pages. After being added to the list, log out and in again once.

### Email Configuration (Optional)

Email is sent by the web app over SMTP (any provider, for example Brevo). Without the `BeerTaste:Smtp:*` settings the dashboard says that email is not configured, and everything else works as normal.

- **Scoring links**: in Setup and Scoring, the dashboard can email each taster their personal scoring link, one at a time or all at once (after a confirmation).
- **Results**: after the results are presented, "Send results email" sends a link to the results to every taster with an email address. A confirmation shows how many will get it and when the results were sent before. "Send test email to me" sends it to the admin only.
- Emails are written in the dashboard's language and sent as plain text plus HTML, so links are clickable in all mail clients.
- The dashboard names the tasters whose email could not be sent; email addresses are masked in log output.

### Firebase Authentication

The web application uses Firebase Authentication with Google sign-in for the admin dashboard. Tasters do not need to log in.

**Firebase Setup:**

1. Go to the [Firebase Console](https://console.firebase.google.com/)
2. Create a new project (or use an existing one)
3. In the Firebase Console, go to **Project Settings** → **General**
4. Scroll down to **Your apps** and click **Add app** → **Web** (</> icon)
5. Register your app and copy the configuration values:
   - `apiKey`
   - `authDomain` (typically `your-project-id.firebaseapp.com`)
   - `projectId`
6. Enable Google Sign-In:
   - Go to **Authentication** → **Sign-in method**
   - Click on **Google** and enable it
   - Add your authorized domains (localhost for development, your production domain)
7. Create a service account key (**Project Settings** → **Service accounts**) and point `BeerTaste:Firebase:ServiceAccountKeyPath` (or `GOOGLE_APPLICATION_CREDENTIALS`) to it

**How it Works:**
- A "Login" link appears in the navigation bar; it opens a Google sign-in popup
- The browser sends the Firebase ID token to the server, which verifies it, creates a session and sets an HttpOnly session cookie (sessions last 90 days)
- The session only carries the email address when Google reports it as verified, and only a verified email can grant admin access
- Users can click "Logout" to sign out

**Security Notes:**
- Firebase API keys are safe to expose in client-side code (they identify your project, not authenticate)
- Admin actions are checked on the server and protected with anti-forgery tokens
- Taster scoring links are secret: the scoring page loads no third-party scripts and sends no referrer

## Development

### Code Style

- **Formatting**: Stroustrup brace style, 120 character line width, CRLF line endings
- **Enforced by**: Fantomas + EditorConfig (CI fails on unformatted code)
- **Naming**: PascalCase for types, camelCase for functions
- **Locale**: Norwegian decimal format (comma separator) supported

### Module Organization

Each `.fs` file is a module with clear single responsibility:

**BeerTaste.Common:**
- **Storage.fs** - Azure Table Storage client setup (7 tables)
- **ScoringState.fs** - Event lifecycle, who may write scores and who may see results
- **BeerTaste.fs** - BeerTaste event types and Azure operations
- **Beers.fs** - Beer domain types and Azure operations
- **Tasters.fs** - Taster domain types, scoring tokens and Azure operations
- **Users.fs** / **Sessions.fs** - Logged-in users, sessions and the admin check
- **Scores.fs** - Score domain, validation and Azure operations
- **Email.fs** - SMTP email (plain text plus HTML) and recipient selection
- **Results.fs** - Statistical analysis (correlations, rankings, age analysis)

**BeerTaste.Console:**
- **Configuration.fs** - Config loading and folder setup
- **Beers.fs** - Beer Excel I/O and TastersSchema creation
- **Tasters.fs** - Taster Excel I/O
- **Workflow.fs** - Orchestration and prompts
- **Program.fs** - Application entry point

**BeerTaste.Web:**
- **Localization.fs** - English/Norwegian translations
- **templates/*.fs** - HTML views for all pages
- **FirebaseAuth.fs** / **AuthMiddleware.fs** - Login and sessions
- **FormHelpers.fs** - Anti-forgery helpers
- **QrCode.fs** - QR codes as inline SVG
- **Program.fs** - Routing, handlers, caching and startup

### Testing

- xUnit tests for BeerTaste.Common in `BeerTaste.Tests` (lifecycle rules, storage entity conversion, scores, statistics, email)
- `dotnet test BeerTaste.Tests/BeerTaste.Tests.fsproj`
- Local end-to-end testing against Azurite

## License

Personal non-commercial use. EPPlus library used under non-commercial license.

## Contributing

This is a personal project. Feel free to fork and adapt for your own use.

## Documentation

- **README.md** (this file) - Project overview and getting started guide
- **BeerTaste.Web/README.md** - Web app configuration and routes
- **PLAN.md** - Direction of the project
- **openspec/** - Specifications and planned changes
- **CLAUDE.md** - Detailed guidance for Claude AI assistant
- **.github/copilot-instructions.md** - GitHub Copilot-specific instructions and code patterns
