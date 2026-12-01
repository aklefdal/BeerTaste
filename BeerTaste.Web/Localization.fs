module BeerTaste.Web.Localization

open System
open Microsoft.AspNetCore.Http

// Language discriminated union
type Language =
    | English
    | Norwegian

// Record type for all translatable strings
type Translations = {
    // Navigation
    Home: string
    Beers: string
    Tasters: string
    Scores: string
    Results: string

    // Page titles
    BeerTastingResults: string
    BestBeers: string
    MostControversialBeers: string
    MostDeviantTasters: string
    MostSimilarTasters: string
    MostFondOfStrongBeers: string
    MostFondOfCheapAlcohol: string
    OldManBeers: string

    // Table headers - Common
    Rank: string
    Name: string
    Beer: string
    Taster: string

    // Table headers - Beers
    Id: string
    Type: string
    Origin: string
    Producer: string
    ABV: string
    Volume: string
    Price: string
    Packaging: string

    // Table headers - Tasters
    Email: string
    BirthYear: string

    // Table headers - Results
    AverageScore: string
    StandardDeviation: string
    CorrelationToAverage: string
    Taster1: string
    Taster2: string
    Correlation: string
    CorrelationToABV: string
    CorrelationToPricePerABV: string
    AgeCorrelation: string

    // Labels and actions
    Description: string
    Date: string
    Highlight: string
    None: string
    LanguageLabel: string

    // Homepage
    WelcomeMessage: string
    NavigateToEvent: string
    EventGuidPlaceholder: string

    // Error messages
    PageNotFound: string
    Error: string

    // Authentication
    Login: string
    Logout: string

    // Taster scoring page
    ScoringPageTitle: string
    Greeting: string -> string
    YourScore: string
    NotScoredYet: string
    SavedScore: int -> string
    ScoreButtonLabel: int -> int -> string
    Previous: string
    Next: string
    AllBeers: string
    ScoredCount: int -> int -> string
    Scored: string
    NotScored: string
    ScoringNotStarted: string
    ScoringNotStartedHelp: string
    Reload: string
    ScoringFinished: string
    YourScores: string
    LinkNotValid: string
    LinkNotValidHelp: string
    ScoreNotSaved: string
    TryAgain: string

    // Admin dashboard
    Admin: string
    ScoringStateLabel: string
    StateSetup: string
    StateScoring: string
    StateClosed: string
    OpenScoring: string
    FinishScoring: string
    ReopenScoring: string
    ConfirmFinish: int -> string
    ConfirmFinishButton: string
    Cancel: string
    MissingBeers: string
    MissingTasters: string
    InvalidTransition: string
    InvalidScore: string
    ScoresLockedInSetup: string
    UnknownBeerOrTaster: string
    Missing: string
    Save: string
    ScoreFor: string -> int -> string
    TasterLinks: string
    CopyLink: string
    Copied: string
    OpenAs: string -> string
    ShowQrCode: string
    NoLink: string
    // Sending taster links by email
    SendLinksToAll: string
    SendLinkByEmail: string
    NoEmailAddress: string
    ConfirmSendLinks: int -> string
    ConfirmSendLinksButton: string
    TastersWithoutEmail: string -> string
    LinksSent: int -> string list -> string
    NoTastersWithEmail: string
    EmailNotConfigured: string
    LinksNotSentWhenClosed: string
    ScoringLinkEmailSubject: string -> string
    /// taster name -> event name -> scoring URL -> plain-text body
    ScoringLinkEmailBody: string -> string -> string -> string
    LoginRequired: string
    LoginRequiredHelp: string
    Forbidden: string
    ForbiddenHelp: string
    RequestRejected: string
    EventNotFound: string
}

// English translations
let englishTranslations: Translations = {
    // Navigation
    Home = "Home"
    Beers = "Beers"
    Tasters = "Tasters"
    Scores = "Scores"
    Results = "Results"

    // Page titles
    BeerTastingResults = "Beer Tasting Results"
    BestBeers = "Best Beers"
    MostControversialBeers = "Most Controversial Beers"
    MostDeviantTasters = "Most Deviant Tasters"
    MostSimilarTasters = "Most Similar Tasters"
    MostFondOfStrongBeers = "Most Fond of Strong Beers"
    MostFondOfCheapAlcohol = "Most Fond of Cheap Alcohol"
    OldManBeers = "Beers Preferred by Older Tasters"

    // Table headers - Common
    Rank = "Rank"
    Name = "Name"
    Beer = "Beer"
    Taster = "Taster"

    // Table headers - Beers
    Id = "Id"
    Type = "Type"
    Origin = "Origin"
    Producer = "Producer"
    ABV = "ABV"
    Volume = "Volume"
    Price = "Price"
    Packaging = "Packaging"

    // Table headers - Tasters
    Email = "Email"
    BirthYear = "Birth Year"

    // Table headers - Results
    AverageScore = "Average Score"
    StandardDeviation = "Standard Deviation"
    CorrelationToAverage = "Correlation to Average"
    Taster1 = "Taster 1"
    Taster2 = "Taster 2"
    Correlation = "Correlation"
    CorrelationToABV = "Correlation to ABV"
    CorrelationToPricePerABV = "Correlation to Price per ABV"
    AgeCorrelation = "Age Correlation"

    // Labels and actions
    Description = "Description"
    Date = "Date"
    Highlight = "Highlight"
    None = "None"
    LanguageLabel = "Language"

    // Homepage
    WelcomeMessage = "Welcome to the beer tasting results!"
    NavigateToEvent = "To view results from an event, navigate to:"
    EventGuidPlaceholder = "/{{beerTasteGuid}}"

    // Error messages
    PageNotFound = "Page not found!"
    Error = "Error"

    // Authentication
    Login = "Login"
    Logout = "Logout"

    // Taster scoring page
    ScoringPageTitle = "Score the beers"
    Greeting = fun name -> $"Hi, {name}!"
    YourScore = "Your score"
    NotScoredYet = "Not scored yet"
    SavedScore = fun value -> $"Saved: {value}"
    ScoreButtonLabel = fun value beerId -> $"Score {value} for beer {beerId}"
    Previous = "Previous"
    Next = "Next"
    AllBeers = "All beers"
    ScoredCount = fun scored total -> $"{scored} of {total} scored"
    Scored = "scored"
    NotScored = "not scored"
    ScoringNotStarted = "Scoring has not started yet."
    ScoringNotStartedHelp = "Reload this page when the host says scoring is open."
    Reload = "Reload"
    ScoringFinished = "Scoring is finished. Thank you!"
    YourScores = "Your scores"
    LinkNotValid = "This link is not valid."
    LinkNotValidHelp = "Ask the host for your personal scoring link."
    ScoreNotSaved = "The score was not saved. Please try again."
    TryAgain = "Try again"

    // Admin dashboard
    Admin = "Admin"
    ScoringStateLabel = "Scoring state"
    StateSetup = "Setup"
    StateScoring = "Scoring open"
    StateClosed = "Scoring finished"
    OpenScoring = "Open scoring"
    FinishScoring = "Finish scoring"
    ReopenScoring = "Reopen scoring"
    ConfirmFinish = fun missing -> $"{missing} scores are missing. Finish scoring anyway?"
    ConfirmFinishButton = "Yes, finish scoring"
    Cancel = "Cancel"
    MissingBeers = "Cannot open scoring: the event has no beers."
    MissingTasters = "Cannot open scoring: the event has no tasters."
    InvalidTransition = "That change of scoring state is not allowed."
    InvalidScore = "A score must be empty or between 1 and 10."
    ScoresLockedInSetup = "Scores cannot be edited before scoring has opened."
    UnknownBeerOrTaster = "Unknown beer or taster."
    Missing = "Missing"
    Save = "Save"
    ScoreFor = fun taster beerId -> $"Score for {taster}, beer {beerId}"
    TasterLinks = "Taster links"
    CopyLink = "Copy link"
    Copied = "Copied"
    OpenAs = fun name -> $"Open as {name}"
    ShowQrCode = "Show QR code"
    NoLink = "No link (taster has no token)"
    SendLinksToAll = "Send links by email to all tasters"
    SendLinkByEmail = "Send by email"
    NoEmailAddress = "No email address"
    ConfirmSendLinks = fun count -> $"Send the personal scoring link by email to {count} tasters?"
    ConfirmSendLinksButton = "Yes, send"
    TastersWithoutEmail = fun names -> $"No email address, will not get an email: {names}"
    LinksSent =
        fun sent failed ->
            let failedText = $"""Could not send the email to: {String.concat ", " failed}."""

            match sent, failed with
            | _, [] -> $"Scoring link sent by email to {sent} taster(s)."
            | 0, _ -> failedText
            | _ -> $"Scoring link sent by email to {sent} taster(s). {failedText}"
    NoTastersWithEmail = "None of the selected tasters have an email address."
    EmailNotConfigured = "Email is not configured on the server, so links cannot be sent by email."
    LinksNotSentWhenClosed = "Scoring is finished, so links are not sent."
    ScoringLinkEmailSubject = fun eventName -> $"Your scoring link: {eventName}"
    ScoringLinkEmailBody =
        fun name eventName url ->
            $"Hi {name},\n\n"
            + $"Here is your personal link for scoring the beers at \"{eventName}\":\n\n"
            + $"{url}\n\n"
            + "Open it on your phone. You do not need to log in. The link is personal, so please do not share it.\n\n"
            + "Cheers!\n"
    LoginRequired = "Log in to see the admin page."
    LoginRequiredHelp = "Use the Login link at the top right, then reload this page."
    Forbidden = "You do not have access to this page."
    ForbiddenHelp = "If you have just been made admin, log out and in again."
    RequestRejected = "The request could not be verified. Reload the page and try again."
    EventNotFound = "Event not found"
}

// Norwegian translations
let norwegianTranslations: Translations = {
    // Navigation
    Home = "Hjem"
    Beers = "Øl"
    Tasters = "Smakere"
    Scores = "Poeng"
    Results = "Resultater"

    // Page titles
    BeerTastingResults = "Ølsmaking resultater"
    BestBeers = "Beste øl"
    MostControversialBeers = "Mest kontroversielle øl"
    MostDeviantTasters = "Mest avvikende smakere"
    MostSimilarTasters = "Mest like smakere"
    MostFondOfStrongBeers = "Mest glad i sterk øl"
    MostFondOfCheapAlcohol = "Mest glad i billig alkohol"
    OldManBeers = "Øl foretrukket av eldre smakere"

    // Table headers - Common
    Rank = "Rang"
    Name = "Navn"
    Beer = "Øl"
    Taster = "Smaker"

    // Table headers - Beers
    Id = "Id"
    Type = "Type"
    Origin = "Opprinnelse"
    Producer = "Produsent"
    ABV = "%"
    Volume = "Volum"
    Price = "Pris"
    Packaging = "Emballasje"

    // Table headers - Tasters
    Email = "E-post"
    BirthYear = "Fødselsår"

    // Table headers - Results
    AverageScore = "Gjennomsnittscore"
    StandardDeviation = "Standardavvik"
    CorrelationToAverage = "Korrelasjon til gjennomsnitt"
    Taster1 = "Smaker 1"
    Taster2 = "Smaker 2"
    Correlation = "Korrelasjon"
    CorrelationToABV = "Korrelasjon til alkoholprosent"
    CorrelationToPricePerABV = "Korrelasjon til pris per alkoholprosent"
    AgeCorrelation = "Alderskorrelasjon"

    // Labels and actions
    Description = "Beskrivelse"
    Date = "Dato"
    Highlight = "Fremhev"
    None = "Ingen"
    LanguageLabel = "Språk"

    // Homepage
    WelcomeMessage = "Velkommen til resultatene fra ølsmakingen!"
    NavigateToEvent = "For å se resultatene fra et arrangement, naviger til:"
    EventGuidPlaceholder = "/{{beerTasteGuid}}"

    // Error messages
    PageNotFound = "Siden ble ikke funnet!"
    Error = "Feil"

    // Authentication
    Login = "Logg inn"
    Logout = "Logg ut"

    // Taster scoring page
    ScoringPageTitle = "Gi poeng"
    Greeting = fun name -> $"Hei, {name}!"
    YourScore = "Dine poeng"
    NotScoredYet = "Ikke gitt poeng ennå"
    SavedScore = fun value -> $"Lagret: {value}"
    ScoreButtonLabel = fun value beerId -> $"{value} poeng for øl {beerId}"
    Previous = "Forrige"
    Next = "Neste"
    AllBeers = "Alle øl"
    ScoredCount = fun scored total -> $"{scored} av {total} har fått poeng"
    Scored = "har poeng"
    NotScored = "mangler poeng"
    ScoringNotStarted = "Poenggivingen har ikke startet ennå."
    ScoringNotStartedHelp = "Last inn siden på nytt når verten sier at poenggivingen er åpnet."
    Reload = "Last inn på nytt"
    ScoringFinished = "Poenggivingen er avsluttet. Takk!"
    YourScores = "Dine poeng"
    LinkNotValid = "Denne lenken er ikke gyldig."
    LinkNotValidHelp = "Be verten om din personlige lenke for poenggiving."
    ScoreNotSaved = "Poengene ble ikke lagret. Prøv igjen."
    TryAgain = "Prøv igjen"

    // Admin dashboard
    Admin = "Admin"
    ScoringStateLabel = "Status for poenggiving"
    StateSetup = "Oppsett"
    StateScoring = "Poenggiving åpen"
    StateClosed = "Poenggiving avsluttet"
    OpenScoring = "Åpne poenggiving"
    FinishScoring = "Avslutt poenggiving"
    ReopenScoring = "Gjenåpne poenggiving"
    ConfirmFinish = fun missing -> $"{missing} poeng mangler. Vil du likevel avslutte poenggivingen?"
    ConfirmFinishButton = "Ja, avslutt poenggivingen"
    Cancel = "Avbryt"
    MissingBeers = "Kan ikke åpne poenggiving: arrangementet har ingen øl."
    MissingTasters = "Kan ikke åpne poenggiving: arrangementet har ingen smakere."
    InvalidTransition = "Den endringen av status er ikke tillatt."
    InvalidScore = "Poeng må være tomme eller mellom 1 og 10."
    ScoresLockedInSetup = "Poeng kan ikke endres før poenggivingen er åpnet."
    UnknownBeerOrTaster = "Ukjent øl eller smaker."
    Missing = "Mangler"
    Save = "Lagre"
    ScoreFor = fun taster beerId -> $"Poeng for {taster}, øl {beerId}"
    TasterLinks = "Lenker til smakerne"
    CopyLink = "Kopier lenke"
    Copied = "Kopiert"
    OpenAs = fun name -> $"Åpne som {name}"
    ShowQrCode = "Vis QR-kode"
    NoLink = "Ingen lenke (smakeren mangler token)"
    SendLinksToAll = "Send lenker på e-post til alle smakerne"
    SendLinkByEmail = "Send på e-post"
    NoEmailAddress = "Mangler e-postadresse"
    ConfirmSendLinks = fun count -> $"Sende den personlige lenken for poenggiving på e-post til {count} smakere?"
    ConfirmSendLinksButton = "Ja, send"
    TastersWithoutEmail = fun names -> $"Mangler e-postadresse og får ikke e-post: {names}"
    LinksSent =
        fun sent failed ->
            let failedText = $"""Kunne ikke sende e-post til: {String.concat ", " failed}."""

            match sent, failed with
            | _, [] -> $"Lenken for poenggiving er sendt på e-post til {sent} smaker(e)."
            | 0, _ -> failedText
            | _ -> $"Lenken for poenggiving er sendt på e-post til {sent} smaker(e). {failedText}"
    NoTastersWithEmail = "Ingen av de valgte smakerne har e-postadresse."
    EmailNotConfigured = "E-post er ikke satt opp på serveren, så lenker kan ikke sendes på e-post."
    LinksNotSentWhenClosed = "Poenggivingen er avsluttet, så lenker sendes ikke."
    ScoringLinkEmailSubject = fun eventName -> $"Din lenke for poenggiving: {eventName}"
    ScoringLinkEmailBody =
        fun name eventName url ->
            $"Hei {name}!\n\n"
            + $"Her er din personlige lenke for å gi poeng til ølene på «{eventName}»:\n\n"
            + $"{url}\n\n"
            + "Åpne den på mobilen. Du trenger ikke logge inn. Lenken er personlig, så ikke del den med andre.\n\n"
            + "Skål!\n"
    LoginRequired = "Logg inn for å se administrasjonssiden."
    LoginRequiredHelp = "Bruk Logg inn-lenken øverst til høyre, og last deretter inn siden på nytt."
    Forbidden = "Du har ikke tilgang til denne siden."
    ForbiddenHelp = "Hvis du nettopp har fått admintilgang, logg ut og inn igjen."
    RequestRejected = "Forespørselen kunne ikke verifiseres. Last inn siden og prøv igjen."
    EventNotFound = "Arrangementet ble ikke funnet"
}

// Get translations for a given language
let getTranslations (language: Language) : Translations =
    match language with
    | English -> englishTranslations
    | Norwegian -> norwegianTranslations

// Language code to Language type conversion
let languageFromCode (code: string) : Language =
    match code.ToLower() with
    | "no"
    | "nb"
    | "nn" -> Norwegian
    | _ -> English

// Language to code conversion
let languageToCode (language: Language) : string =
    match language with
    | English -> "en"
    | Norwegian -> "no"

// Cookie name for language preference
let languageCookieName = "beertaste-language"

// Get language from cookie
let getLanguageFromCookie (ctx: HttpContext) : Language option =
    match ctx.Request.Cookies.TryGetValue(languageCookieName) with
    | true, value ->
        value
        |> Option.ofObj
        |> Option.map languageFromCode
    | _ -> None

// Get language from Accept-Language header
let getLanguageFromHeader (ctx: HttpContext) : Language option =
    match ctx.Request.Headers.TryGetValue("Accept-Language") with
    | true, values ->
        let acceptLanguage = values.ToString().ToLowerInvariant()

        // Split by comma first (language entries), then extract language code before semicolon (quality value)
        let languages =
            acceptLanguage.Split(',', StringSplitOptions.RemoveEmptyEntries)
            |> Array.map _.Split(';').[0].Trim()

        if
            languages
            |> Array.exists (fun lang ->
                lang.StartsWith("no")
                || lang.StartsWith("nb")
                || lang.StartsWith("nn"))
        then
            Some Norwegian
        else
            None
    | false, _ -> None

// Get the current language for the request
let getLanguage (ctx: HttpContext) : Language =
    match getLanguageFromCookie ctx with
    | Some lang -> lang
    | None ->
        match getLanguageFromHeader ctx with
        | Some lang -> lang
        | None -> English // Default to English

// Firebase configuration for client-side authentication
type FirebaseConfig = {
    ApiKey: string
    AuthDomain: string
    ProjectId: string
}

// Check if Firebase config is complete (all required fields present)
let isFirebaseConfigured (config: FirebaseConfig option) : bool =
    match config with
    | Some c ->
        not (String.IsNullOrWhiteSpace(c.ApiKey))
        && not (String.IsNullOrWhiteSpace(c.AuthDomain))
        && not (String.IsNullOrWhiteSpace(c.ProjectId))
    | None -> false
