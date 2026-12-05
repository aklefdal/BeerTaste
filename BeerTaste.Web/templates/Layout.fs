module BeerTaste.Web.Templates.Layout

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Localization

/// The stylesheet URL with a version query that changes with every build, so browsers fetch a new main.css after
/// a deploy instead of using a cached copy (the file is served without Cache-Control).
let mainCssHref =
    let assembly = System.Reflection.Assembly.GetExecutingAssembly()

    let version =
        if System.String.IsNullOrEmpty assembly.Location then
            assembly.ManifestModule.ModuleVersionId.ToString("N")
        else
            System.IO.File.GetLastWriteTimeUtc(assembly.Location).Ticks.ToString()

    $"/main.css?v={version}"

// Generate the Firebase SDK scripts and configuration
let firebaseScripts (firebaseConfig: FirebaseConfig option) (t: Translations) =
    match firebaseConfig with
    | Some config when isFirebaseConfigured firebaseConfig ->
        Fragment() {
            // Firebase SDK scripts
            script (src = "https://www.gstatic.com/firebasejs/10.7.1/firebase-app-compat.js") { () }
            script (src = "https://www.gstatic.com/firebasejs/10.7.1/firebase-auth-compat.js") { () }

            // Firebase initialization and the login widget (no inline script: the CSP forbids it)
            script(src = "/js/firebase-auth.js")
                .attr("data-api-key", config.ApiKey)
                .attr("data-auth-domain", config.AuthDomain)
                .attr("data-project-id", config.ProjectId)
                .attr("data-login-text", t.Login)
                .attr("data-logout-text", t.Logout) {
                ()
            }
        }
    | _ -> Fragment() { () }

/// Per-request values that every page using the shared layout needs.
type PageContext = {
    /// Firebase settings for the login widget (None = no login)
    Firebase: FirebaseConfig option
    /// The current user's admin role for the event shown (on the homepage: global admins only).
    /// Some shows the link to the event's admin dashboard.
    AdminRole: AdminRole option
    /// The scoring state of the event shown (None = no event known); decides the Scores and Results menu links.
    ScoringState: ScoringState option
}

/// True when the current user is admin for the event shown.
let isAdmin (page: PageContext) : bool = page.AdminRole.IsSome

/// What an event page needs to render its admin edit forms. Only given to admins of the event,
/// so visitors get the read-only page.
type AdminForms = {
    /// Renders the hidden anti-forgery input for a form
    Antiforgery: unit -> HtmlElement
    /// The viewer's admin role for the event
    Role: AdminRole
    /// An already translated message to show above the forms
    Notice: string option
}

let adminNotice (forms: AdminForms option) : HtmlElement =
    match forms |> Option.bind _.Notice with
    | Some notice -> p(class' = "admin-notice").attr("role", "alert") { notice }
    | None -> Fragment()

/// Styles of the admin edit forms on the event pages.
let adminFormStyles =
    """
.admin-notice { border: 3px solid #b00020; padding: 10px; font-weight: bold; }
.admin-edit form { display: grid; gap: 4px; max-width: 24em; margin: 8px 0; }
.admin-edit button { justify-self: start; margin-top: 6px; }
.admin-confirm { border: 3px solid #b00020; padding: 10px; margin: 10px 0; }
.admin-confirm button, .admin-edit button { font-size: 1.1em; padding: 8px 16px; cursor: pointer; }
form.inline { display: inline-block; }
"""

// Login widget placeholder (filled by JavaScript when Firebase is configured)
let loginWidget (firebaseConfig: FirebaseConfig option) (t: Translations) : HtmlElement =
    if isFirebaseConfigured firebaseConfig then
        span (id = "login-widget", class' = "login-widget") { raw t.Login }
    else
        span (id = "login-widget", style = "display: none;") { () }

let topNavigation (beerTasteGuid: string) (t: Translations) (currentLanguage: Language) (page: PageContext) =
    // Scores and Results are only linked when the event's state and the viewer's role make the page useful.
    let showLink rule =
        page.ScoringState
        |> Option.exists (rule (isAdmin page))

    div (class' = "nav") {
        a (class' = "nav-button", href = $"/{beerTasteGuid}") {
            span (class' = "icon") { raw "🏠" }
            raw t.Home
        }

        a (class' = "nav-button", href = $"/{beerTasteGuid}/beers") { raw t.Beers }
        a (class' = "nav-button", href = $"/{beerTasteGuid}/tasters") { raw t.Tasters }

        if showLink MenuLinks.showScores then
            a (class' = "nav-button", href = $"/{beerTasteGuid}/scores") { raw t.Scores }

        if showLink MenuLinks.showResults then
            a (class' = "nav-button", href = $"/{beerTasteGuid}/results") { raw t.Results }

        if isAdmin page then
            a (class' = "nav-button", href = $"/{beerTasteGuid}/admin") { raw t.Admin }

        div (style = "float: right; display: flex; align-items: center; gap: 15px;") {
            loginWidget page.Firebase t

            // Visually hidden label for accessibility (screen readers)
            label (for' = "language-selector", class' = "visually-hidden") { raw t.LanguageLabel }

            select (
                id = "language-selector",
                name = "language",
                style = "padding: 5px; font-size: 1.2em;",
                class' = "noto-color-emoji-regular"
            ) {
                option (value = "en", selected = (currentLanguage = English)) { raw "🇬🇧" }
                option (value = "no", selected = (currentLanguage = Norwegian)) { raw "🇳🇴" }
            }
        }
    }

let layout
    (pageTitle: string)
    (beerTasteGuid: string)
    (language: Language)
    (page: PageContext)
    (content: HtmlElement list)
    =
    let t = getTranslations language

    html () {
        head () {
            meta (charset = "utf-8")
            meta (name = "viewport", content = "width=device-width, initial-scale=1")
            link (rel = "preconnect", href = "https://fonts.googleapis.com")
            link (rel = "preconnect", href = "https://fonts.gstatic.com", crossorigin = "true")
            link (rel = "stylesheet", href = "https://fonts.googleapis.com/css2?family=Noto+Color+Emoji&display=swap")
            link (rel = "stylesheet", href = mainCssHref)

            title () { pageTitle }
        }

        body () {
            topNavigation beerTasteGuid t language page

            for element in content do
                element

            // JavaScript for language switching
            script (src = "/js/language.js") { () }

            // Firebase scripts (if configured)
            firebaseScripts page.Firebase t
        }
    }
