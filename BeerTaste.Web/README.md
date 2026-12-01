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

## Scoring

- `/{beerTasteGuid}/admin` — admin dashboard: open/finish/reopen scoring, edit any score, taster links and QR codes.
- `/score/{token}` — a taster's personal scoring page (no login; the token is the secret).

Event data is cached in memory per process and invalidated on every web write. The app assumes a single
instance; with several instances result pages can be up to 10 minutes stale on other instances.
