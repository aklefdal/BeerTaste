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
    LikesCheapAlcohol: string
    AgeCorrelation: string

    // Labels and actions
    Description: string
    Date: string
    Highlight: string
    None: string
    LanguageLabel: string

    // Homepage
    LoginToCreateEvent: string
    CreateEventNeedsVerifiedEmail: string
    CreateEventHeading: string
    ShortNameLabel: string
    /// min length -> max length -> hint about the allowed characters
    ShortNameHint: int -> int -> string
    CreateEventButton: string
    CreateEventHasErrors: string
    YourEvents: string
    ShortNameMissing: string
    /// min length -> max length -> message
    ShortNameInvalid: int -> int -> string
    ShortNameTaken: string
    EventCreated: string

    // Error messages
    PageNotFound: string
    Error: string
    BadRequest: string
    UnexpectedError: string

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
    SeeResults: string
    YourScores: string
    LinkNotValid: string
    LinkNotValidHelp: string
    ScoreNotSaved: string
    TryAgain: string

    // Admin dashboard
    Admin: string
    LifecycleHeading: string
    StepSetupHelp: string
    StepScoringHelp: string
    StepClosedHelp: string
    StepPresentedHelp: string
    StepDone: string
    StepCurrent: string
    StepUpcoming: string
    NowHeading: string
    NowSetup: string
    NowScoring: string
    NowClosed: string
    NowPresented: string
    BeerCount: int -> string
    TasterCount: int -> string
    ReadyToOpen: string
    ShowSignupQr: string
    ScoresGiven: int -> int -> string
    TastersComplete: int -> int -> string
    HandOutLinks: string
    MissingScores: int -> string
    AllScoresIn: string
    CheckResults: string
    SendTestEmailLink: string
    OpenResults: string
    StateSetup: string
    StateScoring: string
    StateClosed: string
    StatePresented: string
    OpenScoring: string
    FinishScoring: string
    ReopenScoring: string
    MarkAsPresented: string
    BackToClosed: string
    ConfirmFinish: int -> string
    ConfirmFinishButton: string
    Cancel: string
    MissingBeers: string
    MissingTasters: string
    InvalidTransition: string
    InvalidScore: string
    ScoresLockedInSetup: string
    ScoresLockedWhenPresented: string
    UnknownBeerOrTaster: string
    Missing: string
    Save: string
    ScoreFor: string -> int -> string
    CopyLink: string
    Copied: string
    // Taster links on the Tasters page (admins of the event)
    CopyLinkOf: string -> string
    ShowQrCodeOf: string -> string
    SendLinkByEmailTo: string -> string
    /// taster name -> heading of the large QR code page
    ScanToScore: string -> string
    BackToTasters: string
    TasterNotFound: string
    TasterHasNoLink: string
    // Sending taster links by email
    SendLinksToAll: string
    ConfirmSendLinks: int -> string
    ConfirmSendLinksButton: string
    TastersWithoutEmail: string -> string
    LinksSent: int -> string list -> string
    NoTastersWithEmail: string
    EmailNotConfigured: string
    LinksNotSentWhenClosed: string
    ScoringLinkEmailSubject: string -> string
    /// The last paragraph of an email sent by an admin action, naming the admin
    SentBy: BeerTaste.Common.AdminSender -> string
    /// taster name -> event name -> scoring URL -> sender line (SentBy) -> plain-text body
    ScoringLinkEmailBody: string -> string -> string -> string option -> string
    // Results email
    ResultsEmailHeading: string
    SendResultsEmail: string
    SendTestEmail: string
    ConfirmSendResults: int -> string
    /// time -> count -> text
    ResultsPreviouslySent: string -> int -> string
    /// time -> count -> text
    ResultsSentInfo: string -> int -> string
    ResultsNotSentYet: string
    ResultsEmailNeedsPresented: string
    TestEmailNeedsClosed: string
    ResultsSent: int -> string list -> string
    TestEmailSent: string
    TestEmailFailed: string
    NoVerifiedEmail: string
    ResultsEmailSubject: string -> string
    /// taster name -> event name -> results URL -> sender line (SentBy) -> plain-text body
    ResultsEmailBody: string -> string -> string -> string option -> string
    // Taster signup page (/{guid}/join)
    SignupPageTitle: string
    SignupHeading: string
    SignupIntro: string
    SignupName: string
    SignupNameHint: string
    SignupEmail: string
    SignupEmailHint: string
    SignupBirthYear: string
    SignupButton: string
    SignupFormHasErrors: string
    NameRequired: string
    NameTooLong: int -> string
    NameInvalidCharacters: string
    NameTaken: string
    EmailRequired: string
    EmailInvalid: string
    BirthYearRequired: string
    BirthYearInvalid: string
    RegistrationClosed: string
    RegistrationClosedHelp: string
    CheckYourEmail: string
    CheckYourEmailHelp: string
    CheckYourEmailFailed: string
    RegisteredEmailSent: string
    RegisteredEmailFailed: string
    SignupEmailSubject: string -> string
    /// taster name -> event name -> scoring URL -> plain-text body
    SignupEmailBody: string -> string -> string -> string
    // Signup and taster editing on the admin dashboard
    SignupSection: string
    SignupSectionHelp: string
    SignupLink: string
    ShowLargeQrCode: string
    ScanToJoin: string
    EditTaster: string
    RemoveTaster: string
    ConfirmRemoveTaster: string -> string
    ConfirmRemoveTasterButton: string
    TasterUpdated: string
    TasterRemoved: string
    TastersLockedWhenPresented: string
    RemoveOnlyInSetup: string
    // Taster editing on the Tasters page (admins of the event)
    EditTastersLink: string
    AddTaster: string
    /// The first cell of the add row
    NewTaster: string
    TasterAdded: string
    EmailAlreadyUsed: string
    // Event details on the Home page (admins of the event)
    EditEvent: string
    EventAdminLabel: string
    EventAdminHelp: string
    EventAdminNone: string
    EventAdminReadOnly: string
    EventUpdated: string
    EventDateInvalid: string
    EventDescriptionTooLong: int -> string
    AdminEmailLocked: string
    EditEventLink: string
    // Beer editing on the Beers page (admins of the event)
    EditBeersLink: string
    EditBeer: string
    AddBeer: string
    RemoveBeer: string
    /// Cancel an edit or the add row
    CancelEdit: string
    /// The id cell of the add row
    NewBeer: string
    /// beer id -> beer name -> question
    ConfirmRemoveBeer: int -> string -> string
    ConfirmRemoveBeerButton: string
    AbvLabel: string
    VolumeLabel: string
    BeerNameRequired: string
    /// field label -> max length -> message
    BeerFieldTooLong: string -> int -> string
    BeerAbvInvalid: string
    BeerVolumeInvalid: string
    BeerPriceInvalid: string
    BeerUpdated: string
    BeerAdded: string
    BeerRemoved: string
    BeersLockedWhenPresented: string
    BeerAddRemoveOnlyInSetup: string
    UnknownBeer: string
    BeerAddFailed: string
    LoginRequired: string
    LoginRequiredHelp: string
    Forbidden: string
    ForbiddenHelp: string
    RequestRejected: string
    EventNotFound: string
    ResultsNotAvailable: string
    ResultsNotAvailableHelp: string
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
    LikesCheapAlcohol = "Likes cheap alcohol"
    AgeCorrelation = "Age Correlation"

    // Labels and actions
    Description = "Description"
    Date = "Date"
    Highlight = "Highlight"
    None = "None"
    LanguageLabel = "Language"

    // Homepage
    LoginToCreateEvent = "Log in to create your event."
    CreateEventNeedsVerifiedEmail =
        "Your login has no verified email address. A verified email address is needed to create an event."
    CreateEventHeading = "Create an event"
    ShortNameLabel = "Short name"
    ShortNameHint = fun min max -> $"{min}–{max} characters: letters a–z, digits, - and _. Cannot be changed later."
    CreateEventButton = "Create event"
    CreateEventHasErrors = "Please correct the fields marked below."
    YourEvents = "Your events"
    ShortNameMissing = "Enter a short name."
    ShortNameInvalid =
        fun min max -> $"The short name must be {min}–{max} characters and use only letters a–z, digits, - and _."
    ShortNameTaken = "That short name is already taken. Choose another."
    EventCreated = "Your event is created. Add beers and tasters, then open scoring."

    // Error messages
    PageNotFound = "Page not found!"
    Error = "Error"
    BadRequest = "The request could not be understood."
    UnexpectedError = "Something went wrong. Please try again later."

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
    SeeResults = "See the results"
    YourScores = "Your scores"
    LinkNotValid = "This link is not valid."
    LinkNotValidHelp = "Ask the host for your personal scoring link."
    ScoreNotSaved = "The score was not saved. Please try again."
    TryAgain = "Try again"

    // Admin dashboard
    Admin = "Admin"
    LifecycleHeading = "Progress"
    StepSetupHelp = "Add beers and tasters, and let guests sign up."
    StepScoringHelp = "Tasters score the beers on their phones."
    StepClosedHelp = "Scoring is closed. Check and correct the scores."
    StepPresentedHelp = "The results are public."
    StepDone = "completed"
    StepCurrent = "current step"
    StepUpcoming = "not started"
    NowHeading = "What now?"
    NowSetup = "Get the beers and tasters ready. Guests can sign up with the QR code."
    NowScoring = "The tasters are scoring. Follow their progress and finish scoring when everyone is done."
    NowClosed = "Nobody can score any more. Check the results before presenting them."
    NowPresented = "The results are presented and public. Send them to the tasters by email."
    BeerCount = fun count -> if count = 1 then "1 beer" else $"{count} beers"
    TasterCount = fun count -> if count = 1 then "1 taster" else $"{count} tasters"
    ReadyToOpen = "Ready to open scoring."
    ShowSignupQr = "Show the signup QR code"
    ScoresGiven = fun given total -> $"{given} of {total} scores given"
    TastersComplete = fun complete total -> $"{complete} of {total} tasters have scored every beer"
    HandOutLinks = "Hand out scoring links on the Tasters page"
    MissingScores =
        fun count ->
            if count = 1 then
                "1 score is missing"
            else
                $"{count} scores are missing"
    AllScoresIn = "All scores are in"
    CheckResults = "Check the results"
    SendTestEmailLink = "Send a test email to yourself"
    OpenResults = "Open the results"
    StateSetup = "Setup"
    StateScoring = "Scoring open"
    StateClosed = "Scoring finished"
    StatePresented = "Results presented"
    OpenScoring = "Open scoring"
    FinishScoring = "Finish scoring"
    ReopenScoring = "Reopen scoring"
    MarkAsPresented = "Mark as presented"
    BackToClosed = "Back to closed"
    ConfirmFinish = fun missing -> $"{missing} scores are missing. Finish scoring anyway?"
    ConfirmFinishButton = "Yes, finish scoring"
    Cancel = "Cancel"
    MissingBeers = "At least two beers are needed to open scoring."
    MissingTasters = "At least two tasters are needed to open scoring."
    InvalidTransition = "That change of scoring state is not allowed."
    InvalidScore = "A score must be empty or between 1 and 10."
    ScoresLockedInSetup = "Scores cannot be edited before scoring has opened."
    ScoresLockedWhenPresented = "The results have been presented. Take the event back to closed to edit scores."
    UnknownBeerOrTaster = "Unknown beer or taster."
    Missing = "Missing"
    Save = "Save"
    ScoreFor = fun taster beerId -> $"Score for {taster}, beer {beerId}"
    CopyLink = "Copy link"
    Copied = "Copied"
    CopyLinkOf = fun name -> $"Copy link of {name}"
    ShowQrCodeOf = fun name -> $"Show QR code of {name}"
    SendLinkByEmailTo = fun name -> $"Email link to {name}"
    ScanToScore = fun name -> $"{name}: scan to score"
    BackToTasters = "Back to tasters"
    TasterNotFound = "Taster not found."
    TasterHasNoLink = "This taster has no scoring link."
    SendLinksToAll = "Send links by email to all tasters"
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
    EmailNotConfigured = "Email is not configured on the server, so nothing can be sent by email."
    LinksNotSentWhenClosed = "Scoring is finished, so links are not sent."
    ScoringLinkEmailSubject = fun eventName -> $"Your scoring link: {eventName}"
    SentBy =
        function
        | BeerTaste.Common.Named(name, email) -> $"Sent by {name} ({email})."
        | BeerTaste.Common.EmailOnly email -> $"Sent by {email}."
    ScoringLinkEmailBody =
        fun name eventName url sentBy ->
            $"Hi {name},\n\n"
            + $"Here is your personal link for scoring the beers at \"{eventName}\":\n\n"
            + $"{url}\n\n"
            + "Open it on your phone. You do not need to log in. The link is personal, so please do not share it.\n\n"
            + "Cheers!\n"
            + (sentBy
               |> Option.map (fun line -> $"\n{line}\n")
               |> Option.defaultValue "")
    ResultsEmailHeading = "Results email"
    SendResultsEmail = "Send results email"
    SendTestEmail = "Send test email to me"
    ConfirmSendResults = fun count -> $"Send the results email to {count} tasters?"
    ResultsPreviouslySent = fun time count -> $"The results were already sent {time} to {count} tasters."
    ResultsSentInfo = fun time count -> $"Results email last sent {time} to {count} tasters."
    ResultsNotSentYet = "The results email has not been sent yet."
    ResultsEmailNeedsPresented = "Mark the results as presented before sending them by email."
    TestEmailNeedsClosed = "The test email can be sent when scoring is finished."
    ResultsSent =
        fun sent failed ->
            let failedText = $"""Could not send the email to: {String.concat ", " failed}."""

            match sent, failed with
            | _, [] -> $"Results email sent to {sent} taster(s)."
            | 0, _ -> failedText
            | _ -> $"Results email sent to {sent} taster(s). {failedText}"
    TestEmailSent = "Test email sent to your email address."
    TestEmailFailed = "The test email could not be sent."
    NoVerifiedEmail = "Your login has no verified email address, so the test email cannot be sent."
    ResultsEmailSubject = fun eventName -> $"Results: {eventName}"
    ResultsEmailBody =
        fun name eventName url sentBy ->
            $"Hi {name},\n\n"
            + $"The results from \"{eventName}\" are ready:\n\n"
            + $"{url}\n\n"
            + "Thank you for taking part!\n"
            + (sentBy
               |> Option.map (fun line -> $"\n{line}\n")
               |> Option.defaultValue "")
    SignupPageTitle = "Sign up"
    SignupHeading = "Sign up as a taster"
    SignupIntro = "Fill in your details to get your personal scoring page."
    SignupName = "Your name"
    SignupNameHint = "Shown to the others in the results. If your name is common, add a surname initial."
    SignupEmail = "Email address"
    SignupEmailHint = "We send the link to your scoring page here."
    SignupBirthYear = "Birth year"
    SignupButton = "Sign up"
    SignupFormHasErrors = "Please correct the fields marked below."
    NameRequired = "Enter your name."
    NameTooLong = fun max -> $"The name can be at most {max} characters."
    NameInvalidCharacters = "The name contains characters that are not allowed: | / \\ # ?"
    NameTaken = "That name is already taken. Choose another, for example with a surname initial."
    EmailRequired = "Enter your email address."
    EmailInvalid = "Enter a valid email address, like name@example.com."
    BirthYearRequired = "Enter your birth year."
    BirthYearInvalid = "Enter a birth year from 1900 to this year, like 1985."
    RegistrationClosed = "Registration is closed."
    RegistrationClosedHelp = "Scoring has already started. Ask the host if you want to join."
    CheckYourEmail = "Check your email"
    CheckYourEmailHelp =
        "This email address is already registered for this tasting. We have sent the link to the scoring page to it again."
    CheckYourEmailFailed =
        "This email address is already registered for this tasting, but we could not send the link. Ask the host for your personal scoring link."
    RegisteredEmailSent = "You are registered! The link to this page has also been sent to your email."
    RegisteredEmailFailed =
        "You are registered! We could not send you an email, so bookmark this page to find it again."
    SignupEmailSubject = fun eventName -> $"You are registered: {eventName}"
    SignupEmailBody =
        fun name eventName url ->
            $"Hi {name},\n\n"
            + $"You are registered as a taster at \"{eventName}\". Here is your personal link for scoring the beers:\n\n"
            + $"{url}\n\n"
            + "Open it on your phone when scoring starts. You do not need to log in. The link is personal, so please do not share it.\n\n"
            + "Cheers!\n"
    SignupSection = "Signup"
    SignupSectionHelp =
        "Guests scan the QR code or open the link to register themselves. Signup closes when scoring opens."
    SignupLink = "Signup link"
    ShowLargeQrCode = "Show large QR code"
    ScanToJoin = "Scan to join the tasting"
    EditTaster = "Edit"
    RemoveTaster = "Remove"
    ConfirmRemoveTaster = fun name -> $"Remove {name} from the tasting? Their scoring link will stop working."
    ConfirmRemoveTasterButton = "Yes, remove"
    TasterUpdated = "The taster was updated."
    TasterRemoved = "The taster was removed."
    TastersLockedWhenPresented = "The results have been presented. Take the event back to closed to edit tasters."
    RemoveOnlyInSetup = "Tasters can only be added or removed before scoring opens."
    EditTastersLink = "Tasters and links"
    AddTaster = "Add taster"
    NewTaster = "New"
    TasterAdded = "The taster was added."
    EmailAlreadyUsed = "Another taster in this tasting already has that email address."
    EditEvent = "Edit event"
    EventAdminLabel = "Event admin"
    EventAdminHelp =
        "Email address of the person who runs this event. They must log in with this address. Leave empty for no event admin."
    EventAdminNone = "No event admin assigned"
    EventAdminReadOnly = "Only the site administrators can change the event admin."
    EventUpdated = "The event was updated."
    EventDateInvalid = "Enter a valid date."
    EventDescriptionTooLong = fun max -> $"The description can be at most {max} characters."
    AdminEmailLocked = "Only the site administrators can change the event admin. Nothing was saved."
    EditEventLink = "Edit event details"
    EditBeersLink = "Edit beers"
    EditBeer = "Edit beer"
    AddBeer = "Add beer"
    RemoveBeer = "Remove beer"
    CancelEdit = "Cancel"
    NewBeer = "New"
    ConfirmRemoveBeer = fun id name -> $"Remove beer {id} ({name}) from the tasting?"
    ConfirmRemoveBeerButton = "Yes, remove"
    AbvLabel = "ABV (%)"
    VolumeLabel = "Volume (liters)"
    BeerNameRequired = "Enter the name of the beer."
    BeerFieldTooLong = fun field max -> $"{field} can be at most {max} characters."
    BeerAbvInvalid = "Enter an ABV from 0 to 100, like 6.5."
    BeerVolumeInvalid = "Enter a volume in liters above 0 and at most 100, like 0.33."
    BeerPriceInvalid = "Enter a price of 0 or more, like 39.90."
    BeerUpdated = "The beer was updated."
    BeerAdded = "The beer was added."
    BeerRemoved = "The beer was removed."
    BeersLockedWhenPresented = "The results have been presented. Take the event back to closed to edit beers."
    BeerAddRemoveOnlyInSetup = "Beers can only be added or removed before scoring opens."
    UnknownBeer = "The beer was not found. Reload the page and try again."
    BeerAddFailed = "The beer could not be added. Try again."
    LoginRequired = "Log in to see the admin page."
    LoginRequiredHelp = "Use the Login link at the top right, then reload this page."
    Forbidden = "You do not have access to this page."
    ForbiddenHelp = "If you have just been made admin, log out and in again."
    RequestRejected = "The request could not be verified. Reload the page and try again."
    EventNotFound = "Event not found"
    ResultsNotAvailable = "The results are not available yet"
    ResultsNotAvailableHelp = "The results will be shown here when they have been presented."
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
    LikesCheapAlcohol = "Liker billig alkohol"
    AgeCorrelation = "Alderskorrelasjon"

    // Labels and actions
    Description = "Beskrivelse"
    Date = "Dato"
    Highlight = "Fremhev"
    None = "Ingen"
    LanguageLabel = "Språk"

    // Homepage
    LoginToCreateEvent = "Logg inn for å lage ditt eget arrangement."
    CreateEventNeedsVerifiedEmail =
        "Innloggingen din har ingen bekreftet e-postadresse. Du trenger en bekreftet e-postadresse for å lage et arrangement."
    CreateEventHeading = "Lag et arrangement"
    ShortNameLabel = "Kortnavn"
    ShortNameHint = fun min max -> $"{min}–{max} tegn: bokstavene a–z, sifre, - og _. Kan ikke endres senere."
    CreateEventButton = "Lag arrangement"
    CreateEventHasErrors = "Rett opp feltene som er merket nedenfor."
    YourEvents = "Dine arrangementer"
    ShortNameMissing = "Skriv inn et kortnavn."
    ShortNameInvalid = fun min max -> $"Kortnavnet må ha {min}–{max} tegn og bare bruke bokstavene a–z, sifre, - og _."
    ShortNameTaken = "Det kortnavnet er allerede tatt. Velg et annet."
    EventCreated = "Arrangementet er laget. Legg til øl og smakere, og åpne så poenggivingen."

    // Error messages
    PageNotFound = "Siden ble ikke funnet!"
    Error = "Feil"
    BadRequest = "Forespørselen kunne ikke forstås."
    UnexpectedError = "Noe gikk galt. Prøv igjen senere."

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
    SeeResults = "Se resultatene"
    YourScores = "Dine poeng"
    LinkNotValid = "Denne lenken er ikke gyldig."
    LinkNotValidHelp = "Be verten om din personlige lenke for poenggiving."
    ScoreNotSaved = "Poengene ble ikke lagret. Prøv igjen."
    TryAgain = "Prøv igjen"

    // Admin dashboard
    Admin = "Admin"
    LifecycleHeading = "Fremdrift"
    StepSetupHelp = "Legg inn øl og smakere, og la gjestene melde seg på."
    StepScoringHelp = "Smakerne gir poeng til ølene på mobilen."
    StepClosedHelp = "Poenggivingen er stengt. Sjekk og rett poengene."
    StepPresentedHelp = "Resultatene er offentlige."
    StepDone = "fullført"
    StepCurrent = "nåværende steg"
    StepUpcoming = "ikke startet"
    NowHeading = "Hva nå?"
    NowSetup = "Gjør klar øl og smakere. Gjestene kan melde seg på med QR-koden."
    NowScoring = "Smakerne gir poeng. Følg med på fremdriften, og avslutt poenggivingen når alle er ferdige."
    NowClosed = "Ingen kan gi poeng lenger. Sjekk resultatene før du presenterer dem."
    NowPresented = "Resultatene er presentert og offentlige. Send dem til smakerne på e-post."
    BeerCount = fun count -> $"{count} øl"
    TasterCount = fun count -> if count = 1 then "1 smaker" else $"{count} smakere"
    ReadyToOpen = "Klar til å åpne poenggivingen."
    ShowSignupQr = "Vis QR-koden for påmelding"
    ScoresGiven = fun given total -> $"{given} av {total} poeng er gitt"
    TastersComplete = fun complete total -> $"{complete} av {total} smakere har gitt poeng til alle ølene"
    HandOutLinks = "Del ut lenker for poenggiving på smakersiden"
    MissingScores = fun count -> $"{count} poeng mangler"
    AllScoresIn = "Alle poengene er gitt"
    CheckResults = "Sjekk resultatene"
    SendTestEmailLink = "Send en test-e-post til deg selv"
    OpenResults = "Åpne resultatene"
    StateSetup = "Oppsett"
    StateScoring = "Poenggiving åpen"
    StateClosed = "Poenggiving avsluttet"
    StatePresented = "Resultatene er presentert"
    OpenScoring = "Åpne poenggiving"
    FinishScoring = "Avslutt poenggiving"
    ReopenScoring = "Gjenåpne poenggiving"
    MarkAsPresented = "Merk som presentert"
    BackToClosed = "Tilbake til avsluttet"
    ConfirmFinish = fun missing -> $"{missing} poeng mangler. Vil du likevel avslutte poenggivingen?"
    ConfirmFinishButton = "Ja, avslutt poenggivingen"
    Cancel = "Avbryt"
    MissingBeers = "Det trengs minst to øl for å åpne poenggivingen."
    MissingTasters = "Det trengs minst to smakere for å åpne poenggivingen."
    InvalidTransition = "Den endringen av status er ikke tillatt."
    InvalidScore = "Poeng må være tomme eller mellom 1 og 10."
    ScoresLockedInSetup = "Poeng kan ikke endres før poenggivingen er åpnet."
    ScoresLockedWhenPresented = "Resultatene er presentert. Sett arrangementet tilbake til avsluttet for å endre poeng."
    UnknownBeerOrTaster = "Ukjent øl eller smaker."
    Missing = "Mangler"
    Save = "Lagre"
    ScoreFor = fun taster beerId -> $"Poeng for {taster}, øl {beerId}"
    CopyLink = "Kopier lenke"
    Copied = "Kopiert"
    CopyLinkOf = fun name -> $"Kopier lenken til {name}"
    ShowQrCodeOf = fun name -> $"Vis QR-koden til {name}"
    SendLinkByEmailTo = fun name -> $"Send lenken på e-post til {name}"
    ScanToScore = fun name -> $"{name}: skann for å gi poeng"
    BackToTasters = "Tilbake til smakerne"
    TasterNotFound = "Fant ikke smakeren."
    TasterHasNoLink = "Denne smakeren har ingen lenke for poenggiving."
    SendLinksToAll = "Send lenker på e-post til alle smakerne"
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
    EmailNotConfigured = "E-post er ikke satt opp på serveren, så ingenting kan sendes på e-post."
    LinksNotSentWhenClosed = "Poenggivingen er avsluttet, så lenker sendes ikke."
    ScoringLinkEmailSubject = fun eventName -> $"Din lenke for poenggiving: {eventName}"
    SentBy =
        function
        | BeerTaste.Common.Named(name, email) -> $"Sendt av {name} ({email})."
        | BeerTaste.Common.EmailOnly email -> $"Sendt av {email}."
    ScoringLinkEmailBody =
        fun name eventName url sentBy ->
            $"Hei {name}!\n\n"
            + $"Her er din personlige lenke for å gi poeng til ølene på «{eventName}»:\n\n"
            + $"{url}\n\n"
            + "Åpne den på mobilen. Du trenger ikke logge inn. Lenken er personlig, så ikke del den med andre.\n\n"
            + "Skål!\n"
            + (sentBy
               |> Option.map (fun line -> $"\n{line}\n")
               |> Option.defaultValue "")
    ResultsEmailHeading = "Resultater på e-post"
    SendResultsEmail = "Send resultatene på e-post"
    SendTestEmail = "Send test-e-post til meg"
    ConfirmSendResults = fun count -> $"Sende resultatene på e-post til {count} smakere?"
    ResultsPreviouslySent = fun time count -> $"Resultatene ble allerede sendt {time} til {count} smakere."
    ResultsSentInfo = fun time count -> $"Resultatene ble sist sendt på e-post {time} til {count} smakere."
    ResultsNotSentYet = "Resultatene er ikke sendt på e-post ennå."
    ResultsEmailNeedsPresented = "Merk resultatene som presentert før du sender dem på e-post."
    TestEmailNeedsClosed = "Test-e-posten kan sendes når poenggivingen er avsluttet."
    ResultsSent =
        fun sent failed ->
            let failedText = $"""Kunne ikke sende e-post til: {String.concat ", " failed}."""

            match sent, failed with
            | _, [] -> $"Resultatene er sendt på e-post til {sent} smaker(e)."
            | 0, _ -> failedText
            | _ -> $"Resultatene er sendt på e-post til {sent} smaker(e). {failedText}"
    TestEmailSent = "Test-e-posten er sendt til e-postadressen din."
    TestEmailFailed = "Test-e-posten kunne ikke sendes."
    NoVerifiedEmail = "Innloggingen din har ingen bekreftet e-postadresse, så test-e-posten kan ikke sendes."
    ResultsEmailSubject = fun eventName -> $"Resultater: {eventName}"
    ResultsEmailBody =
        fun name eventName url sentBy ->
            $"Hei {name}!\n\n"
            + $"Resultatene fra «{eventName}» er klare:\n\n"
            + $"{url}\n\n"
            + "Takk for at du var med!\n"
            + (sentBy
               |> Option.map (fun line -> $"\n{line}\n")
               |> Option.defaultValue "")
    SignupPageTitle = "Påmelding"
    SignupHeading = "Meld deg på som smaker"
    SignupIntro = "Fyll inn opplysningene dine for å få din personlige side for poenggiving."
    SignupName = "Navnet ditt"
    SignupNameHint = "Vises for de andre i resultatene. Har du et vanlig navn, legg til forbokstaven i etternavnet."
    SignupEmail = "E-postadresse"
    SignupEmailHint = "Hit sender vi lenken til siden din for poenggiving."
    SignupBirthYear = "Fødselsår"
    SignupButton = "Meld meg på"
    SignupFormHasErrors = "Rett opp feltene som er merket nedenfor."
    NameRequired = "Skriv inn navnet ditt."
    NameTooLong = fun max -> $"Navnet kan ha høyst {max} tegn."
    NameInvalidCharacters = "Navnet inneholder tegn som ikke er tillatt: | / \\ # ?"
    NameTaken = "Det navnet er allerede tatt. Velg et annet, for eksempel med forbokstaven i etternavnet."
    EmailRequired = "Skriv inn e-postadressen din."
    EmailInvalid = "Skriv inn en gyldig e-postadresse, som navn@eksempel.no."
    BirthYearRequired = "Skriv inn fødselsåret ditt."
    BirthYearInvalid = "Skriv inn et fødselsår fra 1900 til i år, som 1985."
    RegistrationClosed = "Påmeldingen er stengt."
    RegistrationClosedHelp = "Poenggivingen har allerede startet. Spør verten hvis du vil være med."
    CheckYourEmail = "Sjekk e-posten din"
    CheckYourEmailHelp =
        "Denne e-postadressen er allerede påmeldt denne smakingen. Vi har sendt lenken til siden for poenggiving dit igjen."
    CheckYourEmailFailed =
        "Denne e-postadressen er allerede påmeldt denne smakingen, men vi kunne ikke sende lenken. Be verten om din personlige lenke for poenggiving."
    RegisteredEmailSent = "Du er påmeldt! Lenken til denne siden er også sendt til e-posten din."
    RegisteredEmailFailed =
        "Du er påmeldt! Vi kunne ikke sende deg e-post, så legg til et bokmerke for denne siden så du finner den igjen."
    SignupEmailSubject = fun eventName -> $"Du er påmeldt: {eventName}"
    SignupEmailBody =
        fun name eventName url ->
            $"Hei {name}!\n\n"
            + $"Du er påmeldt som smaker på «{eventName}». Her er din personlige lenke for å gi poeng til ølene:\n\n"
            + $"{url}\n\n"
            + "Åpne den på mobilen når poenggivingen starter. Du trenger ikke logge inn. Lenken er personlig, så ikke del den med andre.\n\n"
            + "Skål!\n"
    SignupSection = "Påmelding"
    SignupSectionHelp =
        "Gjestene skanner QR-koden eller åpner lenken for å melde seg på selv. Påmeldingen stenger når poenggivingen åpnes."
    SignupLink = "Lenke til påmelding"
    ShowLargeQrCode = "Vis stor QR-kode"
    ScanToJoin = "Skann for å bli med på smakingen"
    EditTaster = "Rediger"
    RemoveTaster = "Fjern"
    ConfirmRemoveTaster = fun name -> $"Fjerne {name} fra smakingen? Lenken for poenggiving slutter å virke."
    ConfirmRemoveTasterButton = "Ja, fjern"
    TasterUpdated = "Smakeren er oppdatert."
    TasterRemoved = "Smakeren er fjernet."
    TastersLockedWhenPresented =
        "Resultatene er presentert. Sett arrangementet tilbake til avsluttet for å redigere smakere."
    RemoveOnlyInSetup = "Smakere kan bare legges til eller fjernes før poenggivingen åpnes."
    EditTastersLink = "Smakere og lenker"
    AddTaster = "Legg til smaker"
    NewTaster = "Ny"
    TasterAdded = "Smakeren er lagt til."
    EmailAlreadyUsed = "En annen smaker i denne smakingen har allerede den e-postadressen."
    EditEvent = "Rediger arrangementet"
    EventAdminLabel = "Arrangementsadmin"
    EventAdminHelp =
        "E-postadressen til den som leder dette arrangementet. Hen må logge inn med denne adressen. La feltet stå tomt for ingen arrangementsadmin."
    EventAdminNone = "Ingen arrangementsadmin er satt"
    EventAdminReadOnly = "Bare nettstedets administratorer kan endre arrangementsadmin."
    EventUpdated = "Arrangementet er oppdatert."
    EventDateInvalid = "Skriv inn en gyldig dato."
    EventDescriptionTooLong = fun max -> $"Beskrivelsen kan ha høyst {max} tegn."
    AdminEmailLocked = "Bare nettstedets administratorer kan endre arrangementsadmin. Ingenting ble lagret."
    EditEventLink = "Rediger arrangementet"
    EditBeersLink = "Rediger øl"
    EditBeer = "Rediger øl"
    AddBeer = "Legg til øl"
    RemoveBeer = "Fjern øl"
    CancelEdit = "Avbryt"
    NewBeer = "Ny"
    ConfirmRemoveBeer = fun id name -> $"Fjerne øl {id} ({name}) fra smakingen?"
    ConfirmRemoveBeerButton = "Ja, fjern"
    AbvLabel = "Alkohol (%)"
    VolumeLabel = "Volum (liter)"
    BeerNameRequired = "Skriv inn navnet på ølet."
    BeerFieldTooLong = fun field max -> $"{field} kan ha høyst {max} tegn."
    BeerAbvInvalid = "Skriv inn en alkoholprosent fra 0 til 100, som 6,5."
    BeerVolumeInvalid = "Skriv inn et volum i liter over 0 og høyst 100, som 0,33."
    BeerPriceInvalid = "Skriv inn en pris på 0 eller mer, som 39,90."
    BeerUpdated = "Ølet er oppdatert."
    BeerAdded = "Ølet er lagt til."
    BeerRemoved = "Ølet er fjernet."
    BeersLockedWhenPresented = "Resultatene er presentert. Sett arrangementet tilbake til avsluttet for å redigere øl."
    BeerAddRemoveOnlyInSetup = "Øl kan bare legges til eller fjernes før poenggivingen åpnes."
    UnknownBeer = "Ølet ble ikke funnet. Last inn siden og prøv igjen."
    BeerAddFailed = "Ølet kunne ikke legges til. Prøv igjen."
    LoginRequired = "Logg inn for å se administrasjonssiden."
    LoginRequiredHelp = "Bruk Logg inn-lenken øverst til høyre, og last deretter inn siden på nytt."
    Forbidden = "Du har ikke tilgang til denne siden."
    ForbiddenHelp = "Hvis du nettopp har fått admintilgang, logg ut og inn igjen."
    RequestRejected = "Forespørselen kunne ikke verifiseres. Last inn siden og prøv igjen."
    EventNotFound = "Arrangementet ble ikke funnet"
    ResultsNotAvailable = "Resultatene er ikke klare ennå"
    ResultsNotAvailableHelp = "Resultatene vises her når de er presentert."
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
