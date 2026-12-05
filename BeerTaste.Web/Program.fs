open System
open System.Threading.Tasks
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Http
open Microsoft.AspNetCore.ResponseCompression
open Microsoft.Extensions.Caching.Memory
open Microsoft.Extensions.DependencyInjection
open Microsoft.Extensions.Configuration
open Microsoft.Extensions.Hosting
open Microsoft.Extensions.Logging
open Oxpecker
open Oxpecker.ViewEngine
open Oxpecker.ViewEngine.Aria
open BeerTaste.Common
open BeerTaste.Common.Sessions
open BeerTaste.Web
open BeerTaste.Web.AuthMiddleware
open BeerTaste.Web.Templates
open BeerTaste.Web.Localization

type SecretsAnchor = class end

/// Cache Azure Table Storage data per beerTasteGuid, to avoid redundant Azure round-trips when a
/// user navigates between result pages. Data is NOT immutable while an event is in progress: every
/// web write (score, scoring state) must call Invalidate. The scoring page and admin dashboard read
/// scores and state directly from storage. Invalidation is per process (single-instance assumption).
type DataCache(storage: BeerTasteTableStorage, cache: IMemoryCache) =
    let ttl = TimeSpan.FromMinutes(10.0)

    let getOrCreate (key: string) (fetch: unit -> 'T) : 'T =
        match cache.TryGetValue(key) with
        | true, (:? 'T as value) -> value
        | _ ->
            let result = fetch ()
            cache.Set(key, result, ttl)

    member _.FetchBeers(beerTasteGuid: string) =
        getOrCreate $"beers:{beerTasteGuid}" (fun () -> Beers.fetchBeers storage beerTasteGuid)

    member _.FetchTasters(beerTasteGuid: string) =
        getOrCreate $"tasters:{beerTasteGuid}" (fun () -> Tasters.fetchTasters storage beerTasteGuid)

    member _.FetchScores(beerTasteGuid: string) =
        getOrCreate $"scores:{beerTasteGuid}" (fun () -> Scores.fetchScores storage beerTasteGuid)

    member _.FetchBeerTaste(beerTasteGuid: string) =
        getOrCreate $"beertaste:{beerTasteGuid}" (fun () -> BeerTasteStorage.fetchBeerTaste storage beerTasteGuid)

    /// Removes all cached data (beers, tasters, scores, event) for one event.
    member _.Invalidate(beerTasteGuid: string) =
        for prefix in
            [
                "beers"
                "tasters"
                "scores"
                "beertaste"
            ] do
            cache.Remove($"{prefix}:{beerTasteGuid}")

let notFound (s: string) : EndpointHandler = setStatusCode 404 >=> text s

// Read Firebase configuration from IConfiguration
let getFirebaseConfig (config: IConfiguration) : FirebaseConfig option =
    let apiKey =
        config["BeerTaste:Firebase:ApiKey"]
        |> Option.ofObj

    let authDomain =
        config["BeerTaste:Firebase:AuthDomain"]
        |> Option.ofObj

    let projectId =
        config["BeerTaste:Firebase:ProjectId"]
        |> Option.ofObj

    match apiKey, authDomain, projectId with
    | Some ak, Some ad, Some pid ->
        Some {
            ApiKey = ak
            AuthDomain = ad
            ProjectId = pid
        }
    | _ -> None

/// Admin emails from `BeerTaste:AdminEmails`: either an array (AdminEmails:0, AdminEmails__0, ...) or a
/// comma/semicolon separated string. Missing configuration means nobody is admin.
let getAdminEmails (config: IConfiguration) : string list =
    let section = config.GetSection("BeerTaste:AdminEmails")

    let fromArray =
        section.GetChildren()
        |> Seq.choose (fun child -> Option.ofObj child.Value)
        |> Seq.toList

    let fromValue =
        section.Value
        |> Option.ofObj
        |> Option.map (fun value ->
            value.Split(
                [| ','; ';' |],
                StringSplitOptions.RemoveEmptyEntries
                ||| StringSplitOptions.TrimEntries
            )
            |> List.ofArray)
        |> Option.defaultValue []

    fromArray @ fromValue
    |> List.map _.Trim()
    |> List.filter (String.IsNullOrWhiteSpace >> not)

/// SMTP settings for sending taster links, registered as a singleton. Config = None when not configured.
type WebEmail = { Config: EmailConfiguration option }

/// SMTP configuration from `BeerTaste:Smtp:{Server,Port,Username,Password,FromEmail,FromName}` (same as the Console).
let getEmailConfig (config: IConfiguration) : EmailConfiguration option =
    let setting (name: string) =
        config[$"BeerTaste:Smtp:{name}"]
        |> Option.ofObj
        |> Option.defaultValue ""

    Email.configFromSettings
        (setting "Server")
        (setting "Port")
        (setting "Username")
        (setting "Password")
        (setting "FromEmail")
        (setting "FromName")

/// Values every page needs, registered as a singleton at startup.
type PageSettings = {
    Firebase: FirebaseConfig option
    AdminEmails: string list
}

/// The current user's admin role for an event (None = not admin). Without an event (the homepage) only global
/// admins have a role. This is the one place that decides admin status for page rendering and the admin gate.
let adminRole (ctx: HttpContext) (beerTaste: BeerTaste option) : AdminRole option =
    let settings = ctx.RequestServices.GetRequiredService<PageSettings>()

    getCurrentUser ctx
    |> Option.bind (EventAdmins.roleFor settings.AdminEmails (beerTaste |> Option.bind _.AdminEmail))

/// The page context for the current request: Firebase settings and the current user's admin role for the event.
let pageContext (ctx: HttpContext) (beerTaste: BeerTaste option) : Layout.PageContext =
    let settings = ctx.RequestServices.GetRequiredService<PageSettings>()

    {
        Firebase = settings.Firebase
        AdminRole = adminRole ctx beerTaste
        ScoringState = beerTaste |> Option.map _.ScoringState
    }

/// The page context for an event page, using the cached event.
let eventPageContext (dc: DataCache) (beerTasteGuid: string) (ctx: HttpContext) : Layout.PageContext =
    pageContext ctx (dc.FetchBeerTaste beerTasteGuid)

/// Results pages and the score table are shown to admins of the event in every state and to everyone else only
/// when the event is Presented; otherwise a "not available yet" page with status 403. `no-store` on both outcomes,
/// so a browser never shows stale results or a stale "not available" page. Unknown events fall through to the
/// handler.
let requireResultsVisible (dc: DataCache) (beerTasteGuid: string) (handler: EndpointHandler) : EndpointHandler =
    fun ctx ->
        ctx.Response.Headers.CacheControl <- "no-store"

        match dc.FetchBeerTaste beerTasteGuid with
        | Some beerTaste ->
            let page = pageContext ctx (Some beerTaste)

            if ResultsVisibility.canSee (Layout.isAdmin page) beerTaste.ScoringState then
                handler ctx
            else
                ctx.SetStatusCode StatusCodes.Status403Forbidden
                ctx.WriteHtmlView(ResultsIndex.notAvailableView beerTasteGuid (getLanguage ctx) page)
        | None -> handler ctx

/// The user's events: those they are the event admin of, and for a global admin also those without an event admin.
/// Newest date first, then by short name.
let private eventsOfUser (ctx: HttpContext) (allEvents: BeerTaste list) (user: User) : BeerTaste list =
    let settings = ctx.RequestServices.GetRequiredService<PageSettings>()

    allEvents
    |> List.filter (fun event -> EventAdmins.isListed settings.AdminEmails event.AdminEmail user)
    |> List.sortBy (fun event -> -event.Date.DayNumber, event.ShortName)

/// Renders the homepage. `form` = the create form to show (entered values and errors), None = an empty form.
/// Reads the events from storage, not the cache, so a new event is listed at once. `no-store`: the content
/// depends on the user and holds an anti-forgery token.
let private renderHomepage
    (ctx: HttpContext)
    (storage: BeerTasteTableStorage)
    (form: Homepage.CreateEventForm option)
    : Task =
    ctx.Response.Headers.CacheControl <- "no-store"

    let model =
        match getCurrentUser ctx with
        | None -> Homepage.Visitor
        | Some { Email = None } -> Homepage.NoVerifiedEmail
        | Some user ->
            let events = eventsOfUser ctx (BeerTasteStorage.fetchAllBeerTastes storage) user

            let form =
                form
                |> Option.defaultWith (fun () -> Homepage.CreateEventForm.empty (DateTime.Today.ToString("yyyy-MM-dd")))

            Homepage.SignedIn(events, form)

    ctx.WriteHtmlView(
        Homepage.view (getLanguage ctx) (pageContext ctx None) (fun () -> FormHelpers.antiforgeryInput ctx) model
    )

let homepage (storage: BeerTasteTableStorage) : EndpointHandler =
    fun ctx -> renderHomepage ctx storage None

let resultsIndex (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx

        ResultsIndex.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx)
        |> htmlView
        <| ctx

let bestBeers (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.beerAverages beers scores

        BestBeers.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let controversial (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.beerStandardDeviations beers scores

        Controversial.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let deviant (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let tasters = dc.FetchTasters beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.correlationToAverages beers tasters scores

        Deviant.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let similar (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let tasters = dc.FetchTasters beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.correlationBetweenTasters tasters scores

        Similar.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let strongBeers (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let tasters = dc.FetchTasters beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.correlationToAbv beers tasters scores

        StrongBeers.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let cheapAlcohol (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let tasters = dc.FetchTasters beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.correlationToAlcoholPerPrice beers tasters scores

        CheapAlcohol.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let oldManBeers (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let tasters = dc.FetchTasters beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid
        let results = Results.correlationToAge beers tasters scores

        OldManBeers.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) results
        |> htmlView
        <| ctx

let scoresView (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let language = getLanguage ctx
        let beers = dc.FetchBeers beerTasteGuid
        let tasters = dc.FetchTasters beerTasteGuid
        let scores = dc.FetchScores beerTasteGuid

        ScoresView.view beerTasteGuid language (eventPageContext dc beerTasteGuid ctx) beers tasters scores
        |> htmlView
        <| ctx

type SessionRequest = { idToken: string }

let getAuthMe: EndpointHandler =
    fun ctx ->
        task {
            match getCurrentUser ctx with
            | Some user ->
                return!
                    ctx.WriteJsonChunked(
                        {|
                            userId = user.UserId
                            name = user.Name
                            authScheme = user.AuthenticationScheme
                        |}
                    )
            | None ->
                ctx.SetStatusCode 401
                return! ctx.WriteJsonChunked({| error = "Not authenticated" |})
        }

let postAuthSession: EndpointHandler =
    fun ctx ->
        task {
            let! bodyResult =
                task {
                    try
                        match! ctx.Request.ReadFromJsonAsync<SessionRequest>() with
                        | null -> return Error "Invalid request"
                        | body -> return Ok body
                    with _ ->
                        return Error "Invalid request"
                }

            match bodyResult with
            | Error msg ->
                ctx.SetStatusCode 400
                return! ctx.WriteJsonChunked({| error = msg |})
            | Ok body ->
                match! FirebaseAuth.verifyIdToken body.idToken with
                | Error msg ->
                    ctx.SetStatusCode 401
                    return! ctx.WriteJsonChunked({| error = msg |})
                | Ok verifiedToken ->
                    let storage = ctx.RequestServices.GetRequiredService<BeerTasteTableStorage>()

                    let name =
                        verifiedToken.Name
                        |> Option.defaultValue (verifiedToken.Email |> Option.defaultValue "User")

                    // Only a verified email is trusted (it is what grants admin access)
                    let verifiedEmail =
                        if verifiedToken.EmailVerified then
                            verifiedToken.Email
                        else
                            None

                    let! user =
                        Users.getOrCreateUser
                            storage.UsersTableClient
                            AuthSchemeFirebase
                            verifiedToken.Uid
                            name
                            verifiedEmail

                    let sessionId = Guid.NewGuid()
                    let now = DateTimeOffset.UtcNow

                    let session = {
                        SessionId = sessionId
                        UserId = user.UserId
                        AccountId = verifiedToken.Uid
                        AuthScheme = AuthSchemeFirebase
                        Name = user.Name
                        Email = verifiedEmail
                        LastActiveAt = now
                    }

                    do! addSession storage.SessionsTableClient session

                    appendSessionCookie ctx sessionId now
                    return! ctx.WriteJsonChunked({| success = true |})
        }

let postAuthLogout: EndpointHandler =
    fun ctx ->
        task {
            match ctx.Request.Cookies.TryGetValue(SessionCookieName) with
            | true, cookieValue ->
                match Guid.TryParse(cookieValue) with
                | true, sessionId ->
                    let storage = ctx.RequestServices.GetRequiredService<BeerTasteTableStorage>()
                    do! deleteSession storage.SessionsTableClient sessionId
                | false, _ -> ()
            | false, _ -> ()

            ctx.Response.Cookies.Delete(SessionCookieName, CookieOptions(Path = "/"))
            return! ctx.WriteJsonChunked({| success = true |})
        }

// ---------------------------------------------------------------------------
// Shared helpers for scoring and admin handlers
// ---------------------------------------------------------------------------

/// 303 See Other (Post/Redirect/Get).
let seeOther (url: string) (ctx: HttpContext) : Task =
    ctx.Response.StatusCode <- StatusCodes.Status303SeeOther
    ctx.Response.Headers.Location <- url
    Task.CompletedTask

let wantsJson (ctx: HttpContext) =
    ctx.Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)

/// Pages that contain secret taster tokens must not leak them via referrer, indexing or caches.
let setNoLeakHeaders (ctx: HttpContext) =
    ctx.Response.Headers["Referrer-Policy"] <- "no-referrer"
    ctx.Response.Headers["X-Robots-Tag"] <- "noindex, nofollow"
    ctx.Response.Headers.CacheControl <- "no-store"

let formValue (form: IFormCollection) (key: string) : string = form[key].ToString()

let tryParseInt (s: string) : int option =
    match Int32.TryParse(s) with
    | true, v -> Some v
    | false, _ -> None

let isGuid (s: string) = fst (Guid.TryParse(s))

/// Scheme and host of the current request, used to build absolute taster links.
let baseUrl (ctx: HttpContext) =
    $"{ctx.Request.Scheme}://{ctx.Request.Host}"

// ---------------------------------------------------------------------------
// Taster scoring page: /score/{token}
// ---------------------------------------------------------------------------

let private tasterScores (storage: BeerTasteTableStorage) (beerTasteGuid: string) (tasterName: string) =
    Scores.fetchScores storage beerTasteGuid
    |> List.filter (fun s -> s.TasterName = tasterName)
    |> List.choose (fun s -> s.ScoreValue |> Option.map (fun v -> s.BeerId, v))
    |> Map.ofList

let private invalidLink (ctx: HttpContext) : Task =
    ctx.SetStatusCode StatusCodes.Status404NotFound
    ctx.WriteHtmlView(ScoringView.invalidLinkView (getLanguage ctx))

let scoringPage (dc: DataCache) (storage: BeerTasteTableStorage) (token: string) : EndpointHandler =
    fun ctx ->
        setNoLeakHeaders ctx
        let language = getLanguage ctx

        match TasterTokens.resolve storage token with
        | None -> invalidLink ctx
        | Some(beerTasteGuid, tasterName) ->
            // State and scores are read directly from storage (they change during the event)
            match BeerTasteStorage.fetchBeerTaste storage beerTasteGuid with
            | None -> invalidLink ctx
            | Some beerTaste ->
                let beers = dc.FetchBeers beerTasteGuid |> List.sortBy _.Id
                let scores = tasterScores storage beerTasteGuid tasterName

                let requested =
                    ctx.Request.Query["beer"].ToString()
                    |> tryParseInt
                    |> Option.filter (fun id -> beers |> List.exists (fun b -> b.Id = id))

                let firstUnscored =
                    beers
                    |> List.tryFind (fun b -> not (scores.ContainsKey b.Id))
                    |> Option.map _.Id

                let current =
                    requested
                    |> Option.orElse firstUnscored
                    |> Option.orElse (beers |> List.tryHead |> Option.map _.Id)

                let model: ScoringView.ScoringModel = {
                    Token = token
                    BeerTasteGuid = beerTasteGuid
                    EventName = beerTaste.ShortName
                    TasterName = tasterName
                    State = beerTaste.ScoringState
                    Beers = beers
                    Scores = scores
                    CurrentBeerId = current
                    Saved = ctx.Request.Query["saved"].ToString() = "1"
                    Registered = ScoringView.Registration.tryParse (ctx.Request.Query["registered"].ToString())
                }

                ctx.WriteHtmlView(ScoringView.view language (FormHelpers.antiforgeryInput ctx) model)

let postScore (dc: DataCache) (storage: BeerTasteTableStorage) (token: string) : EndpointHandler =
    fun ctx ->
        task {
            setNoLeakHeaders ctx
            let language = getLanguage ctx
            let t = getTranslations language
            let json = wantsJson ctx

            let fail (status: int) (message: string) : Task =
                ctx.SetStatusCode status

                if json then
                    ctx.WriteJsonChunked({| error = message |})
                else
                    ctx.WriteHtmlView(ScoringView.errorView language (Some token) message)

            // The token is the only identification: event and taster are never taken from the client
            match TasterTokens.resolve storage token with
            | None ->
                if json then
                    return! fail StatusCodes.Status404NotFound t.LinkNotValid
                else
                    return! invalidLink ctx
            | Some(beerTasteGuid, tasterName) ->
                match! FormHelpers.validateAntiforgery ctx with
                | Error _ -> return! fail StatusCodes.Status400BadRequest t.RequestRejected
                | Ok() ->
                    match BeerTasteStorage.fetchBeerTaste storage beerTasteGuid with
                    | None -> return! invalidLink ctx
                    | Some beerTaste when not (ScoreWrites.canWrite Actor.Taster beerTaste.ScoringState) ->
                        // Nothing is stored. Without JS, the page itself explains that scoring is not open.
                        let message =
                            match beerTaste.ScoringState with
                            | Closed
                            | Presented -> t.ScoringFinished
                            | _ -> t.ScoringNotStarted

                        if json then
                            return! fail StatusCodes.Status409Conflict message
                        else
                            return! seeOther $"/score/{token}" ctx
                    | Some _ ->
                        let! form = ctx.Request.ReadFormAsync()
                        let beers = dc.FetchBeers beerTasteGuid

                        let beerId =
                            formValue form "beerId"
                            |> tryParseInt
                            |> Option.filter (fun id -> beers |> List.exists (fun b -> b.Id = id))

                        // Tasters always submit a value: clearing is an admin-only action
                        let value =
                            match Scores.parseValue (formValue form "value") with
                            | Ok(Some v) -> Some v
                            | _ -> None

                        match beerId, value with
                        | None, _ -> return! fail StatusCodes.Status400BadRequest t.UnknownBeerOrTaster
                        | _, None -> return! fail StatusCodes.Status400BadRequest t.InvalidScore
                        | Some id, Some v ->
                            let score = {
                                BeerId = id
                                TasterName = tasterName
                                ScoreValue = Some v
                            }

                            match! Scores.upsertScore storage beerTasteGuid score with
                            | Error _ -> return! fail StatusCodes.Status400BadRequest t.InvalidScore
                            | Ok() ->
                                dc.Invalidate beerTasteGuid

                                if json then
                                    let scored = (tasterScores storage beerTasteGuid tasterName).Count

                                    return!
                                        ctx.WriteJsonChunked(
                                            {|
                                                beerId = id
                                                value = v
                                                message = t.SavedScore v
                                                scoredText = t.ScoredCount scored beers.Length
                                            |}
                                        )
                                else
                                    return! seeOther $"/score/{token}?beer={id}&saved=1" ctx
        }
        :> Task

// ---------------------------------------------------------------------------
// Admin dashboard: /{guid}/admin
// ---------------------------------------------------------------------------

let private adminMessage
    (ctx: HttpContext)
    (beerTasteGuid: string)
    (beerTaste: BeerTaste option)
    (status: int)
    (message: string)
    : Task =
    ctx.SetStatusCode status
    ctx.WriteHtmlView(AdminView.messageView beerTasteGuid (getLanguage ctx) (pageContext ctx beerTaste) message)

/// Runs the handler only for a logged-in admin of the event. Not a GUID -> 404, not logged in -> 401 login
/// prompt, unknown event -> 404, not admin for the event -> 403. The event is read from storage (not the cache),
/// so a revoked event admin loses access on their very next request.
let requireAdmin
    (storage: BeerTasteTableStorage)
    (beerTasteGuid: string)
    (handler: User -> AdminRole -> BeerTaste -> EndpointHandler)
    : EndpointHandler =
    fun ctx ->
        setNoLeakHeaders ctx
        let language = getLanguage ctx
        let t = getTranslations language

        if not (isGuid beerTasteGuid) then
            notFound t.PageNotFound ctx
        else
            match getCurrentUser ctx with
            | None ->
                ctx.SetStatusCode StatusCodes.Status401Unauthorized
                ctx.WriteHtmlView(AdminView.loginRequiredView beerTasteGuid language (pageContext ctx None))
            | Some user ->
                match BeerTasteStorage.fetchBeerTaste storage beerTasteGuid with
                | None -> adminMessage ctx beerTasteGuid None StatusCodes.Status404NotFound t.EventNotFound
                | Some beerTaste ->
                    match adminRole ctx (Some beerTaste) with
                    | None ->
                        ctx.SetStatusCode StatusCodes.Status403Forbidden

                        ctx.WriteHtmlView(
                            AdminView.forbiddenView beerTasteGuid language (pageContext ctx (Some beerTaste))
                        )
                    | Some role -> handler user role beerTaste ctx

let private noticeText (t: Translations) (code: string) : string option =
    match code with
    | "missingbeers" -> Some t.MissingBeers
    | "missingtasters" -> Some t.MissingTasters
    | "invalidtransition" -> Some t.InvalidTransition
    | "invalidscore" -> Some t.InvalidScore
    | "locked" -> Some t.ScoresLockedInSetup
    | "presentedlocked" -> Some t.ScoresLockedWhenPresented
    | "unknown" -> Some t.UnknownBeerOrTaster
    | "emailnotconfigured" -> Some t.EmailNotConfigured
    | "linksclosed" -> Some t.LinksNotSentWhenClosed
    | "noemail" -> Some t.NoTastersWithEmail
    | "resultsnotpresented" -> Some t.ResultsEmailNeedsPresented
    | "testnotclosed" -> Some t.TestEmailNeedsClosed
    | "testsent" -> Some t.TestEmailSent
    | "testfailed" -> Some t.TestEmailFailed
    | "noverifiedemail" -> Some t.NoVerifiedEmail
    | "tasterupdated" -> Some t.TasterUpdated
    | "tasterremoved" -> Some t.TasterRemoved
    | "tasteradded" -> Some t.TasterAdded
    | "invalidemail" -> Some t.EmailInvalid
    | "tasterlocked" -> Some t.TastersLockedWhenPresented
    | "removelocked" -> Some t.RemoveOnlyInSetup
    // Event details (Home page)
    | "created" -> Some t.EventCreated
    | "eventupdated" -> Some t.EventUpdated
    | "invaliddate" -> Some t.EventDateInvalid
    | "descriptiontoolong" -> Some(t.EventDescriptionTooLong BeerTasteStorage.MaxDescriptionLength)
    | "adminlocked" -> Some t.AdminEmailLocked
    // Beers page
    | "beerupdated" -> Some t.BeerUpdated
    | "beeradded" -> Some t.BeerAdded
    | "beerremoved" -> Some t.BeerRemoved
    | "beerslocked" -> Some t.BeersLockedWhenPresented
    | "beeraddremovelocked" -> Some t.BeerAddRemoveOnlyInSetup
    | "unknownbeer" -> Some t.UnknownBeer
    | "beeraddfailed" -> Some t.BeerAddFailed
    | _ -> None

/// Notice from the query string: one code, or several separated by commas (e.g. every invalid field of a beer
/// form). "linkssent" and "resultssent" carry their numbers in `sent` and `failed` (comma-separated names).
let private noticeFromQuery (t: Translations) (ctx: HttpContext) : string option =
    let sentAndFailed () =
        let sent =
            ctx.Request.Query["sent"].ToString()
            |> tryParseInt
            |> Option.defaultValue 0

        let failed =
            ctx.Request.Query["failed"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries)
            |> List.ofArray

        sent, failed

    match ctx.Request.Query["notice"].ToString() with
    | "linkssent" -> Some(sentAndFailed () ||> t.LinksSent)
    | "resultssent" -> Some(sentAndFailed () ||> t.ResultsSent)
    | codes ->
        match
            codes.Split(',', StringSplitOptions.RemoveEmptyEntries)
            |> List.ofArray
            |> List.choose (noticeText t)
        with
        | [] -> None
        | texts -> Some(String.concat " " texts)

/// The edit forms of an event page for an admin of the event; None for everyone else.
let private adminForms (ctx: HttpContext) (beerTaste: BeerTaste) (notice: string option) : Layout.AdminForms option =
    adminRole ctx (Some beerTaste)
    |> Option.map (fun role -> {
        Antiforgery = fun () -> FormHelpers.antiforgeryInput ctx
        Role = role
        Notice = notice
    })

/// Renders the Beers page; with edit controls for admins of the event (then `no-store`, as the forms carry an
/// anti-forgery token). `mode` puts one row in edit, add or confirm-remove mode (ignored for visitors).
let private renderBeers
    (ctx: HttpContext)
    (beers: Beer list)
    (beerTaste: BeerTaste)
    (notice: string option)
    (mode: BeersView.BeerRowMode)
    : Task =
    let forms = adminForms ctx beerTaste notice

    if forms.IsSome then
        ctx.Response.Headers.CacheControl <- "no-store"

    ctx.WriteHtmlView(BeersView.view beerTaste (getLanguage ctx) (pageContext ctx (Some beerTaste)) beers forms mode)

/// The row mode the query string asks for: `?edit={id}`, `?remove={id}` or `?add=1`, in that order. `Viewing`
/// unless the viewer is admin for the event, the state allows the action and the beer exists.
let private beerRowMode (ctx: HttpContext) (beerTaste: BeerTaste) (beers: Beer list) : BeersView.BeerRowMode =
    let query (name: string) =
        match ctx.Request.Query[name].ToString() with
        | "" -> None
        | value -> Some value

    let findBeer (value: string) =
        tryParseInt value
        |> Option.bind (fun id -> beers |> List.tryFind (fun b -> b.Id = id))

    let state = beerTaste.ScoringState

    if (adminRole ctx (Some beerTaste)).IsNone then
        BeersView.Viewing
    else
        match query "edit", query "remove", query "add" with
        | Some edit, _, _ ->
            match findBeer edit with
            | Some beer when BeerEdits.canEdit state -> BeersView.Editing(beer.Id, BeersView.beerToInput beer, [])
            | _ -> BeersView.Viewing
        | None, Some remove, _ ->
            match findBeer remove with
            | Some beer when BeerEdits.canAddOrRemove state -> BeersView.ConfirmingRemove beer.Id
            | _ -> BeersView.Viewing
        | None, None, Some "1" when BeerEdits.canAddOrRemove state -> BeersView.Adding(BeersView.emptyInput, [])
        | _ -> BeersView.Viewing

let beersView (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let t = getTranslations (getLanguage ctx)

        match dc.FetchBeerTaste beerTasteGuid with
        | Some beerTaste ->
            let beers = dc.FetchBeers beerTasteGuid
            renderBeers ctx beers beerTaste (noticeFromQuery t ctx) (beerRowMode ctx beerTaste beers)
        | None -> notFound t.EventNotFound ctx

/// Renders the Tasters page; with edit controls and taster links for admins of the event (then `no-store`, as the
/// forms carry an anti-forgery token, the edit row the full email and the link icons the secret scoring links).
/// `mode` puts one row in edit, add or confirm-remove mode (ignored for visitors); `confirmSendAll` = Some (count,
/// names without email) asks the admin to confirm sending the links to all tasters.
let private renderTasters
    (ctx: HttpContext)
    (tasters: Taster list)
    (beerTaste: BeerTaste)
    (notice: string option)
    (confirmSendAll: (int * string list) option)
    (mode: TastersView.TasterRowMode)
    : Task =
    let forms = adminForms ctx beerTaste notice

    let links: TastersView.TasterLinks option =
        forms
        |> Option.map (fun _ -> {
            BaseUrl = baseUrl ctx
            EmailEnabled = ctx.RequestServices.GetRequiredService<WebEmail>().Config.IsSome
            ConfirmSendAll = confirmSendAll
        })

    if forms.IsSome then
        ctx.Response.Headers.CacheControl <- "no-store"

    ctx.WriteHtmlView(
        TastersView.view beerTaste (getLanguage ctx) (pageContext ctx (Some beerTaste)) tasters forms links mode
    )

/// The row mode the query string asks for: `?edit={name}`, `?remove={name}` or `?add=1`, in that order. `Viewing`
/// unless the viewer is admin for the event, the state allows the action and a taster with exactly that name exists.
let private tasterRowMode (ctx: HttpContext) (beerTaste: BeerTaste) (tasters: Taster list) : TastersView.TasterRowMode =
    let query (name: string) =
        match ctx.Request.Query[name].ToString() with
        | "" -> None
        | value -> Some value

    let findTaster (name: string) =
        tasters |> List.tryFind (fun t -> t.Name = name)

    let state = beerTaste.ScoringState

    if (adminRole ctx (Some beerTaste)).IsNone then
        TastersView.Viewing
    else
        match query "edit", query "remove", query "add" with
        | Some edit, _, _ ->
            match findTaster edit with
            | Some taster when TasterEdits.canEdit state ->
                TastersView.Editing(taster.Name, TastersView.tasterToInput taster, [])
            | _ -> TastersView.Viewing
        | None, Some remove, _ ->
            match findTaster remove with
            | Some taster when TasterEdits.canAddOrRemove state -> TastersView.ConfirmingRemove taster.Name
            | _ -> TastersView.Viewing
        | None, None, Some "1" when TasterEdits.canAddOrRemove state -> TastersView.Adding(TastersView.emptyInput, [])
        | _ -> TastersView.Viewing

let tastersView (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let t = getTranslations (getLanguage ctx)

        match dc.FetchBeerTaste beerTasteGuid with
        | Some beerTaste ->
            let tasters = dc.FetchTasters beerTasteGuid
            renderTasters ctx tasters beerTaste (noticeFromQuery t ctx) None (tasterRowMode ctx beerTaste tasters)
        | None -> notFound t.EventNotFound ctx

let beerTasteView (dc: DataCache) (beerTasteGuid: string) : EndpointHandler =
    fun ctx ->
        let t = getTranslations (getLanguage ctx)

        match dc.FetchBeerTaste beerTasteGuid with
        | Some beerTaste ->
            let forms = adminForms ctx beerTaste (noticeFromQuery t ctx)

            if forms.IsSome then
                ctx.Response.Headers.CacheControl <- "no-store"

            ctx.WriteHtmlView(BeerTasteView.view beerTaste (getLanguage ctx) (pageContext ctx (Some beerTaste)) forms)
        | None -> "BeerTaste not found" |> notFound <| ctx

/// Renders the dashboard from fresh storage data (no cache).
let private renderAdmin
    (ctx: HttpContext)
    (storage: BeerTasteTableStorage)
    (beerTaste: BeerTaste)
    (notice: string option)
    (confirm: AdminView.AdminConfirm option)
    : Task =
    let language = getLanguage ctx
    let guid = beerTaste.BeerTasteGuid

    let model: AdminView.AdminModel = {
        BeerTaste = beerTaste
        Beers = Beers.fetchBeers storage guid
        Tasters = Tasters.fetchTasters storage guid
        Scores = Scores.fetchScores storage guid
        BaseUrl = baseUrl ctx
        Notice = notice
        QrSvg = QrCode.svg
        EmailEnabled = ctx.RequestServices.GetRequiredService<WebEmail>().Config.IsSome
        Confirm = confirm
    }

    ctx.WriteHtmlView(
        AdminView.view language (pageContext ctx (Some beerTaste)) (fun () -> FormHelpers.antiforgeryInput ctx) model
    )

let adminPage (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    requireAdmin storage beerTasteGuid (fun _ _ beerTaste ctx ->
        let t = getTranslations (getLanguage ctx)
        renderAdmin ctx storage beerTaste (noticeFromQuery t ctx) None)

/// Common start of admin POSTs: admin check for the event (by requireAdmin, which also looks up the event)
/// and anti-forgery. The handler gets the user, their role and the event.
let private adminPostAs
    (storage: BeerTasteTableStorage)
    (beerTasteGuid: string)
    (handler: User -> AdminRole -> BeerTaste -> IFormCollection -> HttpContext -> Task)
    : EndpointHandler =
    requireAdmin storage beerTasteGuid (fun user role beerTaste ctx ->
        task {
            let t = getTranslations (getLanguage ctx)

            match! FormHelpers.validateAntiforgery ctx with
            | Error _ ->
                return!
                    adminMessage ctx beerTasteGuid (Some beerTaste) StatusCodes.Status400BadRequest t.RequestRejected
            | Ok() ->
                let! form = ctx.Request.ReadFormAsync()
                return! handler user role beerTaste form ctx
        }
        :> Task)

/// adminPostAs for handlers that only need the event.
let private adminPost
    (storage: BeerTasteTableStorage)
    (beerTasteGuid: string)
    (handler: BeerTaste -> IFormCollection -> HttpContext -> Task)
    : EndpointHandler =
    adminPostAs storage beerTasteGuid (fun _ _ beerTaste form ctx -> handler beerTaste form ctx)

let postAdminState (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let adminUrl = $"/{beerTasteGuid}/admin"

            let withNotice code =
                seeOther $"{adminUrl}?notice={code}" ctx

            let changeState (state: ScoringState) =
                BeerTasteStorage.setScoringState storage beerTaste state
                dc.Invalidate beerTasteGuid
                seeOther adminUrl ctx

            let command =
                match formValue form "command" with
                | "open" -> Some Open
                | "finish" -> Some Finish
                | "reopen" -> Some Reopen
                | "present" -> Some Present
                | "unpresent" -> Some Unpresent
                | _ -> None

            match
                command
                |> Option.map (fun c -> c, ScoringState.transition beerTaste.ScoringState c)
            with
            | None
            | Some(_, Error _) -> return! withNotice "invalidtransition"
            | Some(Open, Ok newState) ->
                let beers = Beers.fetchBeers storage beerTasteGuid
                let tasters = Tasters.fetchTasters storage beerTasteGuid

                match OpenScoring.missingRequirements beers.Length tasters.Length with
                | [] ->
                    do! Scores.ensureMatrix storage beerTasteGuid beers tasters
                    return! changeState newState
                | missing ->
                    return!
                        missing
                        |> List.map (function
                            | NeedsTwoBeers -> "missingbeers"
                            | NeedsTwoTasters -> "missingtasters")
                        |> String.concat ","
                        |> withNotice
            | Some(Finish, Ok newState) ->
                let missing =
                    AdminView.missingCount
                        (Beers.fetchBeers storage beerTasteGuid)
                        (Tasters.fetchTasters storage beerTasteGuid)
                        (Scores.fetchScores storage beerTasteGuid)

                if missing > 0 && formValue form "confirm" <> "yes" then
                    return! renderAdmin ctx storage beerTaste None (Some(AdminView.FinishMissing missing))
                else
                    return! changeState newState
            | Some(_, Ok newState) -> return! changeState newState
        })

let postAdminScore (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let adminUrl = $"/{beerTasteGuid}/admin"

            let withNotice code =
                seeOther $"{adminUrl}?notice={code}" ctx

            if not (ScoreWrites.canWrite Actor.Admin beerTaste.ScoringState) then
                return!
                    withNotice (
                        if beerTaste.ScoringState = Presented then
                            "presentedlocked"
                        else
                            "locked"
                    )
            else
                let tasterName = formValue form "tasterName"

                let beerId =
                    formValue form "beerId"
                    |> tryParseInt
                    |> Option.filter (fun id ->
                        Beers.fetchBeers storage beerTasteGuid
                        |> List.exists (fun b -> b.Id = id))

                let tasterExists =
                    Tasters.fetchTasters storage beerTasteGuid
                    |> List.exists (fun t -> t.Name = tasterName)

                match beerId, tasterExists, Scores.parseValue (formValue form "value") with
                | None, _, _
                | _, false, _ -> return! withNotice "unknown"
                | _, _, Error _ -> return! withNotice "invalidscore"
                | Some id, true, Ok value ->
                    let score = {
                        BeerId = id
                        TasterName = tasterName
                        ScoreValue = value
                    }

                    match! Scores.upsertScore storage beerTasteGuid score with
                    | Error _ -> return! withNotice "invalidscore"
                    | Ok() ->
                        dc.Invalidate beerTasteGuid
                        return! seeOther $"{adminUrl}#beer-{id}" ctx
        })

/// Sends the messages over one SMTP connection and returns (number sent, names of recipients that failed).
/// Failures are logged; a connection or login failure means nothing was sent.
let private sendAndReport
    (ctx: HttpContext)
    (emailConfig: EmailConfiguration)
    (what: string)
    (messages: EmailMessage list)
    : Task<int * string list> =
    task {
        let logger = ctx.GetLogger()

        let! results =
            task {
                try
                    return! Email.sendEmails emailConfig messages
                with ex ->
                    logger.LogError(ex, "Could not connect to the SMTP server to send {What}", what)

                    return
                        messages
                        |> List.map (fun m -> m, Error ex.Message)
            }

        let failed =
            results
            |> List.choose (fun (message, result) ->
                match result with
                | Ok() -> None
                | Error error ->
                    logger.LogWarning("Email ({What}) failed: {Error}", what, error)
                    Some message.ToName)

        return results.Length - failed.Length, failed
    }

/// Who sent an admin email: the sender line for the body (in the request's language) and the Reply-To address.
/// Both None if the admin's login has no verified email address (roles require one, so this should not happen).
let private adminSenderOf (t: Translations) (user: User) : string option * (string * string) option =
    match user.Email with
    | Some email ->
        let sender = Email.adminSender user.Name email

        let replyTo =
            match sender with
            | Named(name, address) -> name, address
            | EmailOnly address -> "", address

        Some(t.SentBy sender), Some replyTo
    | None -> None, None

/// Names of the selected tasters that are not among the recipients (no usable email address).
let private namesWithoutEmail (selected: Taster list) (recipientNames: string list) : string list =
    let names = Set.ofList recipientNames

    selected
    |> List.map _.Name
    |> List.filter (names.Contains >> not)

/// Sends the results email to every taster with an email address, after a confirmation step. Only in Presented.
/// Records when it was sent and to how many when at least one email was sent.
let postAdminSendResults (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPostAs storage beerTasteGuid (fun user _ beerTaste form ctx ->
        task {
            let t = getTranslations (getLanguage ctx)
            let adminUrl = $"/{beerTasteGuid}/admin"
            let sentBy, replyTo = adminSenderOf t user

            let withNotice code =
                seeOther $"{adminUrl}?notice={code}#results-email" ctx

            match ctx.RequestServices.GetRequiredService<WebEmail>().Config with
            | None -> return! withNotice "emailnotconfigured"
            | Some _ when not (AdminView.canSendResults beerTaste.ScoringState) ->
                return! withNotice "resultsnotpresented"
            | Some emailConfig ->
                let tasters = Tasters.fetchTasters storage beerTasteGuid
                let recipients = Email.resultsRecipients tasters
                let withoutEmail = namesWithoutEmail tasters (recipients |> List.map (fun (t, _) -> t.Name))

                if recipients.IsEmpty then
                    return! withNotice "noemail"
                elif formValue form "confirm" <> "yes" then
                    return!
                        renderAdmin
                            ctx
                            storage
                            beerTaste
                            None
                            (Some(AdminView.SendResults(recipients.Length, withoutEmail)))
                else
                    let resultsUrl = $"{baseUrl ctx}/{beerTasteGuid}/results"

                    let messages =
                        recipients
                        |> List.map (fun (taster, email) -> {
                            To = email
                            ToName = taster.Name
                            Subject = t.ResultsEmailSubject beerTaste.ShortName
                            Body = t.ResultsEmailBody taster.Name beerTaste.ShortName resultsUrl sentBy
                            ReplyTo = replyTo
                        })

                    let! sent, failed = sendAndReport ctx emailConfig "results" messages

                    if sent > 0 then
                        BeerTasteStorage.recordResultsSent storage beerTaste DateTimeOffset.UtcNow sent
                        dc.Invalidate beerTasteGuid

                    let failedParam = Uri.EscapeDataString(String.concat "," failed)

                    return!
                        seeOther $"{adminUrl}?notice=resultssent&sent={sent}&failed={failedParam}#results-email" ctx
        })

/// Sends the results email only to the logged-in admin's verified email address. Not recorded.
/// Allowed when scoring is finished (Closed or Presented).
let postAdminSendTest (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPostAs storage beerTasteGuid (fun user _ beerTaste _ ctx ->
        task {
            let t = getTranslations (getLanguage ctx)
            let adminUrl = $"/{beerTasteGuid}/admin"

            let withNotice code =
                seeOther $"{adminUrl}?notice={code}#results-email" ctx

            match ctx.RequestServices.GetRequiredService<WebEmail>().Config, user with
            | None, _ -> return! withNotice "emailnotconfigured"
            | Some _, _ when not (AdminView.canSendTest beerTaste.ScoringState) -> return! withNotice "testnotclosed"
            | Some emailConfig, { Email = Some email } ->
                let sentBy, replyTo = adminSenderOf t user

                let message = {
                    To = email
                    ToName = user.Name
                    Subject = t.ResultsEmailSubject beerTaste.ShortName
                    Body =
                        t.ResultsEmailBody
                            user.Name
                            beerTaste.ShortName
                            $"{baseUrl ctx}/{beerTasteGuid}/results"
                            sentBy
                    ReplyTo = replyTo
                }

                let! sent, _ = sendAndReport ctx emailConfig "test results" [ message ]
                return! withNotice (if sent = 1 then "testsent" else "testfailed")
            | Some _, _ -> return! withNotice "noverifiedemail"
        })

/// Large signup QR code for a projector or TV. Admin only.
let adminSignupQr (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    requireAdmin storage beerTasteGuid (fun _ _ beerTaste ctx ->
        let language = getLanguage ctx
        let url = AdminView.signupUrl (baseUrl ctx) beerTasteGuid

        ctx.WriteHtmlView(
            AdminView.signupQrView language (pageContext ctx (Some beerTaste)) beerTaste url (QrCode.svg url)
        ))

/// Large QR code of one taster's scoring link (`?name=` = the exact taster name), for a taster who lost their link.
/// Admin only; read from storage. `requireAdmin` sets `no-store` and `no-referrer`, as the page holds a secret.
let adminTasterQr (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    requireAdmin storage beerTasteGuid (fun _ _ beerTaste ctx ->
        let language = getLanguage ctx
        let t = getTranslations language
        let name = ctx.Request.Query["name"].ToString()

        let found =
            Tasters.fetchTasters storage beerTasteGuid
            |> List.indexed
            |> List.tryFind (fun (_, taster) -> taster.Name = name)

        match found with
        | None -> adminMessage ctx beerTasteGuid (Some beerTaste) StatusCodes.Status404NotFound t.TasterNotFound
        | Some(_, { Token = None }) ->
            adminMessage ctx beerTasteGuid (Some beerTaste) StatusCodes.Status200OK t.TasterHasNoLink
        | Some(index, ({ Token = Some token } as taster)) ->
            let url = $"{baseUrl ctx}/score/{token}"

            ctx.WriteHtmlView(
                AdminView.tasterQrView
                    language
                    (pageContext ctx (Some beerTaste))
                    beerTaste
                    taster.Name
                    index
                    (QrCode.svg url)
            ))

let private tasterInput (form: IFormCollection) : TastersView.TasterInput = {
    Name = formValue form "name"
    Email = formValue form "email"
    BirthYear = formValue form "birthYear"
}

let private tastersNotice (beerTasteGuid: string) (code: string) (ctx: HttpContext) : Task =
    seeOther $"/{beerTasteGuid}/tasters?notice={code}" ctx

/// Redirects to the Tasters page with a notice, scrolled to the taster's row (its position in the fresh list).
let private tastersNoticeAt (storage: BeerTasteTableStorage) (beerTasteGuid: string) code name (ctx: HttpContext) =
    let fragment =
        Tasters.fetchTasters storage beerTasteGuid
        |> List.tryFindIndex (fun t -> t.Name = name)
        |> Option.map (fun index -> "#" + TastersView.rowId index)
        |> Option.defaultValue ""

    seeOther $"/{beerTasteGuid}/tasters?notice={code}{fragment}" ctx

/// Sends tasters their personal scoring link by email. Form: taster = name (one taster, sent at once) or
/// empty (all tasters with an email address, after a confirmation step on the Tasters page). Only in Setup and
/// Scoring. Redirects to the Tasters page: at the taster's row for one taster, at the send button for all.
let postAdminSendLinks (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPostAs storage beerTasteGuid (fun user _ beerTaste form ctx ->
        task {
            let t = getTranslations (getLanguage ctx)
            let sentBy, replyTo = adminSenderOf t user
            let tasterName = formValue form "taster"
            let sendToAll = String.IsNullOrEmpty tasterName

            let withNotice (code: string) =
                if sendToAll then
                    seeOther $"/{beerTasteGuid}/tasters?notice={code}#send-links" ctx
                else
                    tastersNoticeAt storage beerTasteGuid code tasterName ctx

            match ctx.RequestServices.GetRequiredService<WebEmail>().Config with
            | None -> return! withNotice "emailnotconfigured"
            | Some _ when not (TastersView.canSendLinks beerTaste.ScoringState) -> return! withNotice "linksclosed"
            | Some emailConfig ->
                let tasters = Tasters.fetchTasters storage beerTasteGuid

                let selected =
                    if sendToAll then
                        tasters
                    else
                        tasters
                        |> List.filter (fun t -> t.Name = tasterName)

                let recipients = Email.scoringLinkRecipients selected

                let withoutEmail = namesWithoutEmail selected (recipients |> List.map (fun (t, _, _) -> t.Name))

                if selected.IsEmpty then
                    return! withNotice "unknown"
                elif recipients.IsEmpty then
                    return! withNotice "noemail"
                elif sendToAll && formValue form "confirm" <> "yes" then
                    return!
                        renderTasters
                            ctx
                            tasters
                            beerTaste
                            None
                            (Some(recipients.Length, withoutEmail))
                            TastersView.Viewing
                else
                    let messages =
                        recipients
                        |> List.map (fun (taster, email, token) -> {
                            To = email
                            ToName = taster.Name
                            Subject = t.ScoringLinkEmailSubject beerTaste.ShortName
                            Body =
                                t.ScoringLinkEmailBody
                                    taster.Name
                                    beerTaste.ShortName
                                    $"{baseUrl ctx}/score/{token}"
                                    sentBy
                            ReplyTo = replyTo
                        })

                    let! sent, failed = sendAndReport ctx emailConfig "taster links" messages
                    let failedParam = Uri.EscapeDataString(String.concat "," failed)
                    return! withNotice $"linkssent&sent={sent}&failed={failedParam}"
        })

/// Renders the Tasters page with status 422 and the row still in edit (or add) mode with the entered values.
let private renderTastersInvalid
    (ctx: HttpContext)
    (tasters: Taster list)
    (beerTaste: BeerTaste)
    (mode: TastersView.TasterRowMode)
    : Task =
    ctx.SetStatusCode StatusCodes.Status422UnprocessableEntity
    renderTasters ctx tasters beerTaste None None mode

/// Edits a taster's name, email and birth year (Setup, Scoring, Closed). A rename keeps token and scores.
/// Form: originalName, name, email, birthYear.
let postAdminTaster (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let withNotice code = tastersNotice beerTasteGuid code ctx

            if not (TasterEdits.canEdit beerTaste.ScoringState) then
                return! withNotice "tasterlocked"
            else
                let originalName = formValue form "originalName"
                let input = tasterInput form
                let tasters = Tasters.fetchTasters storage beerTasteGuid

                let invalid errors =
                    renderTastersInvalid ctx tasters beerTaste (TastersView.Editing(originalName, input, errors))

                if
                    not (
                        tasters
                        |> List.exists (fun t -> t.Name = originalName)
                    )
                then
                    return! withNotice "unknown"
                else
                    match
                        Tasters.validateAdminEdit
                            DateTime.UtcNow.Year
                            tasters
                            originalName
                            input.Name
                            input.Email
                            input.BirthYear
                    with
                    | Error errors -> return! invalid errors
                    | Ok updated ->
                        let! result = TasterUpdates.updateTaster storage beerTasteGuid originalName updated
                        dc.Invalidate beerTasteGuid

                        match result with
                        | Ok saved -> return! tastersNoticeAt storage beerTasteGuid "tasterupdated" saved.Name ctx
                        | Error NameTaken -> return! invalid [ NameAlreadyTaken ]
                        | Error TasterNotFound -> return! withNotice "unknown"
        })

/// Adds a taster with a new scoring token, without sending an email. Only in Setup. Email and birth year are
/// optional, but the email must not belong to another taster. Form: name, email, birthYear.
let postAdminAddTaster (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            if not (TasterEdits.canAddOrRemove beerTaste.ScoringState) then
                return! tastersNotice beerTasteGuid "removelocked" ctx
            else
                let input = tasterInput form
                let tasters = Tasters.fetchTasters storage beerTasteGuid

                let invalid errors =
                    renderTastersInvalid ctx tasters beerTaste (TastersView.Adding(input, errors))

                match Tasters.validateAdminAdd DateTime.UtcNow.Year tasters input.Name input.Email input.BirthYear with
                | Error errors -> return! invalid errors
                | Ok taster ->
                    let! result = Tasters.addTaster storage beerTasteGuid taster
                    dc.Invalidate beerTasteGuid

                    match result with
                    | Ok added -> return! tastersNoticeAt storage beerTasteGuid "tasteradded" added.Name ctx
                    | Error _ -> return! invalid [ NameAlreadyTaken ]
        })

/// Removes a taster after a confirmation step in the taster's row. Only in Setup. Form: taster = name, confirm = yes.
let postAdminRemoveTaster (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let withNotice code = tastersNotice beerTasteGuid code ctx

            if not (TasterEdits.canAddOrRemove beerTaste.ScoringState) then
                return! withNotice "removelocked"
            else
                let tasterName = formValue form "taster"
                let tasters = Tasters.fetchTasters storage beerTasteGuid

                match
                    tasters
                    |> List.tryFind (fun t -> t.Name = tasterName)
                with
                | None -> return! withNotice "unknown"
                | Some taster when formValue form "confirm" <> "yes" ->
                    return! renderTasters ctx tasters beerTaste None None (TastersView.ConfirmingRemove taster.Name)
                | Some taster ->
                    do! Tasters.removeTaster storage beerTasteGuid taster
                    dc.Invalidate beerTasteGuid
                    return! withNotice "tasterremoved"
        })

// ---------------------------------------------------------------------------
// Event details (Home page) and beers (Beers page), edited by admins of the event
// ---------------------------------------------------------------------------

let private sameEmail (a: string option) (b: string option) =
    let normalized =
        Option.map (fun (s: string) -> s.Trim())
        >> Option.filter (fun s -> s <> "")

    match normalized a, normalized b with
    | Some x, Some y -> String.Equals(x, y, StringComparison.OrdinalIgnoreCase)
    | None, None -> true
    | _ -> false

/// Saves the description and date, and for a global admin the event admin email. Allowed in every state.
/// Form: description, date, adminEmail (global admins only; empty clears the assignment).
let postAdminEvent (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPostAs storage beerTasteGuid (fun _ role beerTaste form ctx ->
        task {
            let withNotice (code: string) =
                seeOther $"/{beerTasteGuid}?notice={code}" ctx

            // None when the form has no admin email field (the event admin's form never has one)
            let postedAdminEmail =
                if form.ContainsKey "adminEmail" then
                    Some((formValue form "adminEmail").Trim())
                else
                    None

            let adminEmailChanged =
                postedAdminEmail
                |> Option.exists (fun posted -> not (sameEmail (Some posted) beerTaste.AdminEmail))

            let adminEmail =
                match postedAdminEmail with
                | None
                | Some "" -> Ok None
                | Some posted -> Tasters.validateEmail posted |> Result.map Some

            if
                adminEmailChanged
                && not (EventAdmins.canAssignAdmin (Some role))
            then
                return! withNotice "adminlocked"
            else
                match
                    BeerTasteStorage.validateDetails (formValue form "description") (formValue form "date"), adminEmail
                with
                | Error errors, _ ->
                    let codes =
                        errors
                        |> List.map (function
                            | DescriptionTooLong -> "descriptiontoolong"
                            | DateInvalid -> "invaliddate")

                    return! withNotice (String.concat "," codes)
                | _, Error _ -> return! withNotice "invalidemail"
                | Ok(description, date), Ok newAdminEmail ->
                    BeerTasteStorage.updateDetails storage beerTaste description date

                    if adminEmailChanged then
                        BeerTasteStorage.setAdminEmail storage beerTaste newAdminEmail

                    dc.Invalidate beerTasteGuid
                    return! withNotice "eventupdated"
        })

let private beerInput (form: IFormCollection) : BeerInput = {
    Name = formValue form "name"
    BeerType = formValue form "beerType"
    Origin = formValue form "origin"
    Producer = formValue form "producer"
    ABV = formValue form "abv"
    Volume = formValue form "volume"
    Price = formValue form "price"
    Packaging = formValue form "packaging"
}

let private beersNotice (beerTasteGuid: string) (code: string) (ctx: HttpContext) : Task =
    seeOther $"/{beerTasteGuid}/beers?notice={code}" ctx

/// Redirects to the Beers page with a notice, scrolled to the beer's row.
let private beersNoticeAt (beerTasteGuid: string) (code: string) (beerId: int) (ctx: HttpContext) : Task =
    seeOther $"/{beerTasteGuid}/beers?notice={code}#beer-{beerId}" ctx

/// Renders the Beers page with status 422 and the row still in edit (or add) mode with the entered values.
let private renderBeersInvalid
    (ctx: HttpContext)
    (beers: Beer list)
    (beerTaste: BeerTaste)
    (mode: BeersView.BeerRowMode)
    : Task =
    ctx.SetStatusCode StatusCodes.Status422UnprocessableEntity
    renderBeers ctx beers beerTaste None mode

/// Edits a beer's details (everything except its id) in Setup, Scoring and Closed.
/// Form: beerId, name, beerType, origin, producer, abv, volume, price, packaging.
let postAdminBeer (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let withNotice code = beersNotice beerTasteGuid code ctx

            if not (BeerEdits.canEdit beerTaste.ScoringState) then
                return! withNotice "beerslocked"
            else
                match formValue form "beerId" |> tryParseInt with
                | None -> return! withNotice "unknownbeer"
                | Some beerId ->
                    let input = beerInput form

                    match Beers.validateBeer beerId input with
                    | Error errors ->
                        let beers = Beers.fetchBeers storage beerTasteGuid

                        if beers |> List.exists (fun b -> b.Id = beerId) then
                            return! renderBeersInvalid ctx beers beerTaste (BeersView.Editing(beerId, input, errors))
                        else
                            return! withNotice "unknownbeer"
                    | Ok beer ->
                        let! result = Beers.updateBeer storage beerTasteGuid beer
                        dc.Invalidate beerTasteGuid

                        match result with
                        | Ok _ -> return! beersNoticeAt beerTasteGuid "beerupdated" beer.Id ctx
                        | Error _ -> return! withNotice "unknownbeer"
        })

/// Adds a beer with the next free id. Only in Setup. If another admin took the id at the same time, the id is
/// computed again and the insert retried once. Form: name, beerType, origin, producer, abv, volume, price, packaging.
let postAdminAddBeer (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let withNotice code = beersNotice beerTasteGuid code ctx

            if not (BeerEdits.canAddOrRemove beerTaste.ScoringState) then
                return! withNotice "beeraddremovelocked"
            else
                let input = beerInput form

                match Beers.validateBeer 0 input with
                | Error errors ->
                    let beers = Beers.fetchBeers storage beerTasteGuid
                    return! renderBeersInvalid ctx beers beerTaste (BeersView.Adding(input, errors))
                | Ok beer ->
                    let add () =
                        let id = Beers.nextBeerId (Beers.fetchBeers storage beerTasteGuid)
                        Beers.addBeer storage beerTasteGuid { beer with Id = id }

                    let! result =
                        task {
                            match! add () with
                            | Error BeerIdTaken -> return! add ()
                            | result -> return result
                        }

                    dc.Invalidate beerTasteGuid

                    match result with
                    | Ok added -> return! beersNoticeAt beerTasteGuid "beeradded" added.Id ctx
                    | Error _ -> return! withNotice "beeraddfailed"
        })

/// Removes a beer after a confirmation step. Only in Setup (no score rows exist yet). Form: beerId, confirm = yes.
let postAdminRemoveBeer (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    adminPost storage beerTasteGuid (fun beerTaste form ctx ->
        task {
            let withNotice code = beersNotice beerTasteGuid code ctx

            if not (BeerEdits.canAddOrRemove beerTaste.ScoringState) then
                return! withNotice "beeraddremovelocked"
            else
                let beers = Beers.fetchBeers storage beerTasteGuid

                match
                    formValue form "beerId"
                    |> tryParseInt
                    |> Option.bind (fun id -> beers |> List.tryFind (fun b -> b.Id = id))
                with
                | None -> return! withNotice "unknownbeer"
                | Some beer when formValue form "confirm" <> "yes" ->
                    return! renderBeers ctx beers beerTaste None (BeersView.ConfirmingRemove beer.Id)
                | Some beer ->
                    do! Beers.removeBeer storage beerTasteGuid beer.Id
                    dc.Invalidate beerTasteGuid
                    return! withNotice "beerremoved"
        })

// ---------------------------------------------------------------------------
// Taster signup: /{guid}/join
// ---------------------------------------------------------------------------

/// Sends one email if SMTP is configured. True when it was sent; failures are logged by sendAndReport.
let private sendOne (ctx: HttpContext) (what: string) (message: EmailMessage) : Task<bool> =
    task {
        match ctx.RequestServices.GetRequiredService<WebEmail>().Config with
        | None -> return false
        | Some emailConfig ->
            let! sent, _ = sendAndReport ctx emailConfig what [ message ]
            return sent = 1
    }

let private signupNotFound (ctx: HttpContext) : Task =
    let language = getLanguage ctx
    let t = getTranslations language
    ctx.SetStatusCode StatusCodes.Status404NotFound
    ctx.WriteHtmlView(SignupView.messageView language t.PageNotFound t.EventNotFound)

/// Runs the handler for a known event (read from storage, as the state changes during the event); 404 otherwise.
let private withSignupEvent
    (storage: BeerTasteTableStorage)
    (beerTasteGuid: string)
    (handler: BeerTaste -> HttpContext -> Task)
    : EndpointHandler =
    fun ctx ->
        // The page changes with the event's state, and the redirect target holds a secret token
        setNoLeakHeaders ctx

        if not (isGuid beerTasteGuid) then
            signupNotFound ctx
        else
            match BeerTasteStorage.fetchBeerTaste storage beerTasteGuid with
            | None -> signupNotFound ctx
            | Some beerTaste -> handler beerTaste ctx

let signupPage (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    withSignupEvent storage beerTasteGuid (fun beerTaste ctx ->
        let language = getLanguage ctx

        if not (TasterEdits.canAddOrRemove beerTaste.ScoringState) then
            ctx.WriteHtmlView(SignupView.closedView language beerTaste.ShortName)
        else
            let model: SignupView.SignupModel = {
                BeerTasteGuid = beerTasteGuid
                EventName = beerTaste.ShortName
                Values = SignupView.SignupValues.empty
                Errors = []
                NameTaken = false
            }

            ctx.WriteHtmlView(SignupView.formView language (FormHelpers.antiforgeryInput ctx) model))

/// Creates an event from the homepage form (shortName, description, date) in Setup, with the creator's verified
/// email as its event admin, and redirects to its admin dashboard. Bad anti-forgery token -> 400, not logged
/// in -> 401, no verified email -> 403, invalid input -> 422 with the homepage form and the entered values.
let postCreateEvent (storage: BeerTasteTableStorage) : EndpointHandler =
    fun ctx ->
        task {
            let t = getTranslations (getLanguage ctx)

            match! FormHelpers.validateAntiforgery ctx with
            | Error _ ->
                ctx.SetStatusCode StatusCodes.Status400BadRequest
                return! ctx.WriteText t.RequestRejected
            | Ok() ->
                match getCurrentUser ctx with
                | None ->
                    ctx.SetStatusCode StatusCodes.Status401Unauthorized
                    return! renderHomepage ctx storage None
                | Some { Email = None } ->
                    ctx.SetStatusCode StatusCodes.Status403Forbidden
                    return! renderHomepage ctx storage None
                | Some { Email = Some email } ->
                    let! form = ctx.Request.ReadFormAsync()
                    let shortName = formValue form "shortName"
                    let description = formValue form "description"
                    let date = formValue form "date"

                    let existing =
                        BeerTasteStorage.fetchAllBeerTastes storage
                        |> List.map _.ShortName

                    match BeerTasteStorage.validateNewEvent existing shortName description date with
                    | Error errors ->
                        ctx.SetStatusCode StatusCodes.Status422UnprocessableEntity

                        return!
                            renderHomepage
                                ctx
                                storage
                                (Some {
                                    ShortName = shortName
                                    Description = description
                                    Date = date
                                    Errors = errors
                                })
                    | Ok(shortName, description, date) ->
                        let beerTasteGuid =
                            BeerTasteStorage.addBeerTaste
                                storage.BeerTasteTableClient
                                shortName
                                description
                                date
                                (Some email)

                        return! seeOther $"/{beerTasteGuid}/admin?notice=created" ctx
        }
        :> Task

/// Registers a taster: validation, duplicate email (resend the existing link), unique name, insert, confirmation
/// email, then 303 to the new taster's scoring page.
let postSignup (dc: DataCache) (storage: BeerTasteTableStorage) (beerTasteGuid: string) : EndpointHandler =
    withSignupEvent storage beerTasteGuid (fun beerTaste ctx ->
        task {
            let language = getLanguage ctx
            let t = getTranslations language

            match! FormHelpers.validateAntiforgery ctx with
            | Error _ ->
                ctx.SetStatusCode StatusCodes.Status400BadRequest
                return! ctx.WriteHtmlView(SignupView.messageView language t.SignupPageTitle t.RequestRejected)
            | Ok() when not (TasterEdits.canAddOrRemove beerTaste.ScoringState) ->
                ctx.SetStatusCode StatusCodes.Status409Conflict
                return! ctx.WriteHtmlView(SignupView.closedView language beerTaste.ShortName)
            | Ok() ->
                let! form = ctx.Request.ReadFormAsync()

                let values: SignupView.SignupValues = {
                    Name = formValue form "name"
                    Email = formValue form "email"
                    BirthYear = formValue form "birthYear"
                }

                let showForm (errors: TasterFieldError list) (nameTaken: bool) : Task =
                    ctx.SetStatusCode StatusCodes.Status422UnprocessableEntity

                    let model: SignupView.SignupModel = {
                        BeerTasteGuid = beerTasteGuid
                        EventName = beerTaste.ShortName
                        Values = values
                        Errors = errors
                        NameTaken = nameTaken
                    }

                    ctx.WriteHtmlView(SignupView.formView language (FormHelpers.antiforgeryInput ctx) model)

                let scoringLinkEmail (taster: Taster) (email: string) (token: string) : EmailMessage = {
                    To = email
                    ToName = taster.Name
                    Subject = t.SignupEmailSubject beerTaste.ShortName
                    Body = t.SignupEmailBody taster.Name beerTaste.ShortName $"{baseUrl ctx}/score/{token}"
                    ReplyTo = None
                }

                match Tasters.validateSignup DateTime.UtcNow.Year values.Name values.Email values.BirthYear with
                | Error errors -> return! showForm errors false
                | Ok taster ->
                    let tasters = Tasters.fetchTasters storage beerTasteGuid
                    let email = taster.Email |> Option.defaultValue ""

                    match Tasters.findByEmail tasters email with
                    | Some existing ->
                        // Send the existing link to the address; never show it, or the existing name, on screen
                        let! sent =
                            match existing.Token with
                            | Some token -> sendOne ctx "signup link again" (scoringLinkEmail existing email token)
                            | None -> Task.FromResult false

                        return! ctx.WriteHtmlView(SignupView.checkEmailView language beerTaste.ShortName sent)
                    | None when Tasters.nameTaken tasters taster.Name -> return! showForm [] true
                    | None ->
                        match! Tasters.addTaster storage beerTasteGuid taster with
                        | Error _ -> return! showForm [] true
                        | Ok added ->
                            dc.Invalidate beerTasteGuid
                            let token = added.Token |> Option.defaultValue ""
                            let! sent = sendOne ctx "signup confirmation" (scoringLinkEmail added email token)

                            let registered =
                                ScoringView.Registration.toQueryValue (
                                    if sent then
                                        ScoringView.EmailSent
                                    else
                                        ScoringView.EmailFailed
                                )

                            return! seeOther $"/score/{token}?registered={registered}" ctx
        }
        :> Task)

let endpoints (dc: DataCache) storage =
    // Results pages and the score table are hidden from non-admins until the event is presented
    let resultsGate (handler: string -> EndpointHandler) (beerTasteGuid: string) =
        requireResultsVisible dc beerTasteGuid (handler beerTasteGuid)

    [
        GET [
            route "/" (homepage storage)
            route "/auth/me" getAuthMe
            routef "/score/{%s}" (scoringPage dc storage)
            routef "/{%s}/admin" (adminPage storage)
            routef "/{%s}/admin/signup-qr" (adminSignupQr storage)
            routef "/{%s}/admin/taster-qr" (adminTasterQr storage)
            routef "/{%s}/results" (resultsGate (resultsIndex dc))
            routef "/{%s}/results/bestbeers" (resultsGate (bestBeers dc))
            routef "/{%s}/results/controversial" (resultsGate (controversial dc))
            routef "/{%s}/results/deviant" (resultsGate (deviant dc))
            routef "/{%s}/results/strongbeers" (resultsGate (strongBeers dc))
            routef "/{%s}/results/similar" (resultsGate (similar dc))
            routef "/{%s}/results/cheapalcohol" (resultsGate (cheapAlcohol dc))
            routef "/{%s}/results/oldmanbeers" (resultsGate (oldManBeers dc))
            routef "/{%s}/beers" (beersView dc)
            routef "/{%s}/tasters" (tastersView dc)
            routef "/{%s}/join" (signupPage storage)
            routef "/{%s}/scores" (resultsGate (scoresView dc))
            routef "/{%s}" (beerTasteView dc)
        ]
        POST [
            route "/auth/session" postAuthSession
            route "/auth/logout" postAuthLogout
            route "/events" (postCreateEvent storage)
            routef "/score/{%s}" (postScore dc storage)
            routef "/{%s}/join" (postSignup dc storage)
            routef "/{%s}/admin/state" (postAdminState dc storage)
            routef "/{%s}/admin/score" (postAdminScore dc storage)
            routef "/{%s}/admin/send-links" (postAdminSendLinks storage)
            routef "/{%s}/admin/send-results" (postAdminSendResults dc storage)
            routef "/{%s}/admin/send-test" (postAdminSendTest storage)
            routef "/{%s}/admin/taster" (postAdminTaster dc storage)
            routef "/{%s}/admin/remove-taster" (postAdminRemoveTaster dc storage)
            routef "/{%s}/admin/add-taster" (postAdminAddTaster dc storage)
            routef "/{%s}/admin/event" (postAdminEvent dc storage)
            routef "/{%s}/admin/beer" (postAdminBeer dc storage)
            routef "/{%s}/admin/add-beer" (postAdminAddBeer dc storage)
            routef "/{%s}/admin/remove-beer" (postAdminRemoveBeer dc storage)
        ]
    ]

let errorView errorCode (errorText: string) (language: Language) =
    let t = getTranslations language

    html () {
        body (style = "width: 800px; margin: 0 auto") {
            h1 (style = "text-align: center; color: red") { raw $"{t.Error} <i>%d{errorCode}</i>" }
            p () { errorText }
        }
    }

let notFoundHandler (ctx: HttpContext) =
    let language = getLanguage ctx
    let t = getTranslations language
    let logger = ctx.GetLogger()
    logger.LogWarning("Unhandled 404 error")
    ctx.SetStatusCode 404
    ctx.WriteHtmlView(errorView 404 t.PageNotFound language)

let errorHandler (ctx: HttpContext) (next: RequestDelegate) : Task =
    task {
        try
            return! next.Invoke(ctx)
        with
        | :? ModelBindException
        | :? RouteParseException as ex ->
            let language = getLanguage ctx
            let logger = ctx.GetLogger()
            logger.LogWarning(ex, "Unhandled 400 error")
            ctx.SetStatusCode StatusCodes.Status400BadRequest
            return! ctx.WriteHtmlView(errorView 400 (getTranslations language).BadRequest language)
        | ex ->
            let language = getLanguage ctx
            let logger = ctx.GetLogger()
            logger.LogError(ex, "Unhandled 500 error")
            ctx.SetStatusCode StatusCodes.Status500InternalServerError
            return! ctx.WriteHtmlView(errorView 500 (getTranslations language).UnexpectedError language)
    }

/// Content-Security-Policy. No inline scripts (they live in wwwroot/js); inline styles are still allowed
/// (the templates use style attributes and <style> blocks). Sources, framing, plugins, <base> and form
/// targets are restricted. Firebase login (signInWithPopup) needs gstatic/apis.google.com scripts, the
/// Google token endpoints and a frame from the auth domain.
let contentSecurityPolicy (firebase: FirebaseConfig option) =
    let frameSrc =
        match firebase with
        | Some config when isFirebaseConfigured firebase -> $"https://{config.AuthDomain} https://accounts.google.com"
        | _ -> "'none'"

    String.concat "; " [
        "default-src 'self'"
        "script-src 'self' https://www.gstatic.com https://apis.google.com"
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com"
        "font-src 'self' https://fonts.gstatic.com"
        "img-src 'self' data:"
        "connect-src 'self' https://identitytoolkit.googleapis.com https://securetoken.googleapis.com https://www.googleapis.com"
        $"frame-src {frameSrc}"
        "frame-ancestors 'none'"
        "object-src 'none'"
        "base-uri 'self'"
        "form-action 'self'"
    ]

/// Security headers on every response. Set before the handler runs, so handlers can override them
/// (the scoring page sets Referrer-Policy: no-referrer). HSTS is added by UseHsts.
let securityHeaders (csp: string) (ctx: HttpContext) (next: RequestDelegate) : Task =
    let headers = ctx.Response.Headers
    headers["Content-Security-Policy"] <- csp
    headers["X-Content-Type-Options"] <- "nosniff"
    headers["X-Frame-Options"] <- "DENY"
    headers["Referrer-Policy"] <- "strict-origin-when-cross-origin"
    headers["Permissions-Policy"] <- "camera=(), microphone=(), geolocation=(), payment=(), usb=()"
    // Not same-origin: Firebase's login popup must be able to talk back to the opener
    headers["Cross-Origin-Opener-Policy"] <- "same-origin-allow-popups"
    headers["Cross-Origin-Resource-Policy"] <- "same-origin"
    next.Invoke(ctx)

let configureApp (appBuilder: WebApplication) (dc: DataCache) storage =
    let csp = contentSecurityPolicy (appBuilder.Services.GetRequiredService<PageSettings>().Firebase)

    if not (appBuilder.Environment.IsDevelopment()) then
        appBuilder.UseHsts() |> ignore

    appBuilder
        .Use(Func<HttpContext, RequestDelegate, Task>(securityHeaders csp))
        .Use(errorHandler)
        .UseResponseCompression()
        .UseStaticFiles()
        .Use(Func<HttpContext, RequestDelegate, Task>(fun ctx next -> sessionAuthMiddleware next ctx))
        .UseRouting()
        .UseAntiforgery()
        .UseOxpecker(endpoints dc storage)
    |> ignore

[<EntryPoint>]
let main args =
    let builder = WebApplication.CreateBuilder(args)

    let config = builder.Configuration.AddUserSecrets<SecretsAnchor>().AddEnvironmentVariables().Build()

    match
        config["BeerTaste:TableStorageConnectionString"]
        |> Option.ofObj
    with
    | None ->
        printfn "Error: Missing connection string 'BeerTaste:TableStorageConnectionString' in configuration"

        printfn
            "Set it using: dotnet user-secrets set \"BeerTaste:TableStorageConnectionString\" \"<your-connection-string>\""

        1
    | Some connStr ->
        let storage = BeerTasteTableStorage(connStr)

        builder.Services
            .AddResponseCompression(fun opts ->
                opts.EnableForHttps <- true
                opts.Providers.Add<BrotliCompressionProvider>()
                opts.Providers.Add<GzipCompressionProvider>())
            .AddRouting()
            .AddOxpecker()
            .AddMemoryCache()
            .AddAntiforgery()
            .AddHsts(fun opts ->
                opts.MaxAge <- TimeSpan.FromDays(365.0)
                opts.IncludeSubDomains <- true)
            .AddSingleton(storage)
            .AddSingleton({ Config = getEmailConfig config })
            .AddSingleton(
                {
                    Firebase = getFirebaseConfig config
                    AdminEmails = getAdminEmails config
                }
            )
        |> ignore

        FirebaseAuth.initialize config

        let app = builder.Build()
        let cache = app.Services.GetRequiredService<IMemoryCache>()
        let dc = DataCache(storage, cache)

        if app.Services.GetRequiredService<PageSettings>().AdminEmails.IsEmpty then
            app.Logger.LogWarning("No 'BeerTaste:AdminEmails' configured: nobody can use the admin dashboard")

        if app.Services.GetRequiredService<WebEmail>().Config.IsNone then
            app.Logger.LogWarning(
                "No complete 'BeerTaste:Smtp' configuration: taster links and the results email cannot be sent"
            )

        configureApp app dc storage
        app.Run()
        0
