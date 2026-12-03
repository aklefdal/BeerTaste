module BeerTaste.Web.Templates.Layout

open Oxpecker.ViewEngine
open BeerTaste.Web.Localization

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
    /// True when the current user is an admin: shows the link to the event's admin dashboard
    IsAdmin: bool
}

// Login widget placeholder (filled by JavaScript when Firebase is configured)
let loginWidget (firebaseConfig: FirebaseConfig option) (t: Translations) : HtmlElement =
    if isFirebaseConfigured firebaseConfig then
        span (id = "login-widget", class' = "login-widget") { raw t.Login }
    else
        span (id = "login-widget", style = "display: none;") { () }

let topNavigation (beerTasteGuid: string) (t: Translations) (currentLanguage: Language) (page: PageContext) =
    div (class' = "nav") {
        a (class' = "nav-button", href = $"/{beerTasteGuid}") {
            span (class' = "icon") { raw "🏠" }
            raw t.Home
        }

        a (class' = "nav-button", href = $"/{beerTasteGuid}/beers") { raw t.Beers }
        a (class' = "nav-button", href = $"/{beerTasteGuid}/tasters") { raw t.Tasters }
        a (class' = "nav-button", href = $"/{beerTasteGuid}/scores") { raw t.Scores }
        a (class' = "nav-button", href = $"/{beerTasteGuid}/results") { raw t.Results }

        if page.IsAdmin then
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
            link (rel = "stylesheet", href = "/main.css")

            title () { raw pageTitle }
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
