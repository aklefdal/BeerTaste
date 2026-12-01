# BeerTaste.Web

Oxpecker web app that shows beer tasting events and their results, lets tasters score beers from their
phones and gives admins a dashboard to run the scoring.

## Run locally

```powershell
dotnet run --project BeerTaste.Web/BeerTaste.Web.fsproj   # http://localhost:5000
```

## Configuration

Read from user secrets (shared with the Console, ID `beertaste-5f8f1d6d-b9a5-4e4a-b0d0-3c3c52e6c6c2`) and
environment variables (`BeerTaste__...`).

| Key | Required | Description |
|---|---|---|
| `BeerTaste:TableStorageConnectionString` | yes | Azure Table Storage connection string |
| `BeerTaste:Firebase:ProjectId` | yes | Firebase project id |
| `BeerTaste:Firebase:ApiKey`, `BeerTaste:Firebase:AuthDomain` | no | Enables the login widget |
| `BeerTaste:Firebase:ServiceAccountKeyPath` | no | Service account key (or use `GOOGLE_APPLICATION_CREDENTIALS`) |
| `BeerTaste:AdminEmails` | no | Emails that may use the admin dashboard. Missing = nobody is admin |
| `BeerTaste:Smtp:{Server,Port,Username,Password,FromEmail}` | no | SMTP for emailing tasters their scoring link and the results from the dashboard. Missing = the dashboard says email is not configured |
| `BeerTaste:Smtp:FromName` | no | Sender name (defaults to `FromEmail`) |

### Admin emails

A user is admin when they are logged in with Firebase and their **verified** email is in
`BeerTaste:AdminEmails` (case-insensitive). Set it as an array, or as one comma-separated string:

```powershell
dotnet user-secrets set "BeerTaste:AdminEmails:0" "admin@example.com" --project BeerTaste.Web
dotnet user-secrets set "BeerTaste:AdminEmails:1" "other@example.com" --project BeerTaste.Web
# or
dotnet user-secrets set "BeerTaste:AdminEmails" "admin@example.com,other@example.com" --project BeerTaste.Web
```

In Azure App Service use the app settings `BeerTaste__AdminEmails__0`, `BeerTaste__AdminEmails__1`, ...
(or a single `BeerTaste__AdminEmails` with a comma-separated list).

Sessions created before the email was stored have no email, so an admin must log out and in again once.

### Emailing taster links

With `BeerTaste:Smtp:*` configured, the dashboard can email each taster their personal scoring link, either
one taster at a time or all tasters with an email address (after a confirmation). This is only offered before
and during scoring, and the email is written in the dashboard's language. In Azure App Service use the app settings
`BeerTaste__Smtp__Server`, `BeerTaste__Smtp__Port`, `BeerTaste__Smtp__Username`, `BeerTaste__Smtp__Password`,
`BeerTaste__Smtp__FromEmail` and `BeerTaste__Smtp__FromName`.

## Running a tasting

1. **Setup**: push beers and tasters with the Console. The dashboard (`/{guid}/admin`) shows taster links, QR
   codes and "Send links by email". Admins see an "Admin" link to the dashboard on every event page.
2. **Scoring**: "Open scoring". Tasters score on `/score/{token}`; the dashboard shows progress and lets the admin
   correct scores.
3. **Closed**: "Finish scoring" (asks for confirmation when scores are missing). Results and the score table are still
   hidden from everyone but admins, so the admin can prepare. "Send test email to me" sends the results email to the
   admin's own verified address.
4. **Presented**: "Mark as presented" makes the results and the score table public, and enables "Send results email"
   (to every taster with an email address, after a confirmation that also shows any earlier send). "Back to closed"
   hides the results again. Nobody can change scores in this state.

Results routes (`/{guid}/results`, `/{guid}/results/*`) and `/{guid}/scores` return a 403 "results not yet available"
page to non-admins until the event is presented. Events created before scoring states existed count as presented.

Admin actions: `POST /{guid}/admin/state` (`command` = `open`, `finish`, `reopen`, `present`, `unpresent`),
`/admin/score`, `/admin/send-links`, `/admin/send-results` and `/admin/send-test`. All require an admin and a valid
anti-forgery token.

## Scoring

- `/{beerTasteGuid}/admin` — admin dashboard: open/finish/reopen scoring, edit any score, taster links and QR codes.
- `/score/{token}` — a taster's personal scoring page (no login; the token is the secret).

Event data is cached in memory per process and invalidated on every web write. The app assumes a single
instance; with several instances result pages can be up to 10 minutes stale on other instances.
