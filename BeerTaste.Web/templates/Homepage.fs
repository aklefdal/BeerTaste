module BeerTaste.Web.Templates.Homepage

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Localization
open BeerTaste.Web.Templates.Layout

/// The create-event form: the entered values (raw strings) and the errors of the last submission.
type CreateEventForm = {
    ShortName: string
    Description: string
    Date: string
    Errors: NewEventError list
}

module CreateEventForm =
    /// An empty form with the given default date (yyyy-MM-dd).
    let empty (date: string) = {
        ShortName = ""
        Description = ""
        Date = date
        Errors = []
    }

/// What the homepage shows: an invitation to log in, a message that a verified email is needed,
/// or the user's events (those they are admin for) and the create form.
type HomepageModel =
    | Visitor
    | NoVerifiedEmail
    | SignedIn of events: BeerTaste list * form: CreateEventForm

let errorText (t: Translations) (error: NewEventError) : string =
    match error with
    | NewEventError.ShortNameMissing -> t.ShortNameMissing
    | NewEventError.ShortNameInvalid ->
        t.ShortNameInvalid BeerTasteStorage.MinShortNameLength BeerTasteStorage.MaxShortNameLength
    | NewEventError.ShortNameTaken -> t.ShortNameTaken
    | NewEventError.DescriptionTooLong -> t.EventDescriptionTooLong BeerTasteStorage.MaxDescriptionLength
    | NewEventError.DateInvalid -> t.EventDateInvalid

/// A labelled input with an optional hint and the error messages, linked through aria-describedby.
let private field
    (id: string)
    (name: string)
    (label': string)
    (hint: string option)
    (errors: string list)
    (configure: input -> input)
    (value: string)
    : HtmlElement =
    let hintId = $"{id}-hint"
    let errorId = $"{id}-error"

    let describedBy =
        [
            if hint.IsSome then
                hintId
            if not errors.IsEmpty then
                errorId
        ]
        |> String.concat " "

    let withIf condition (attrName: string) (attrValue: string) (el: input) : input =
        if condition then el.attr (attrName, attrValue) else el

    let inputElement =
        input (id = id, name = name, value = value)
        |> withIf (not errors.IsEmpty) "aria-invalid" "true"
        |> withIf (describedBy <> "") "aria-describedby" describedBy
        |> configure

    div (class' = "field") {
        label().attr("for", id) { label' }

        match hint with
        | Some text -> small (id = hintId) { text }
        | None -> Fragment()

        inputElement

        if not errors.IsEmpty then
            p (id = errorId, class' = "field-error") { String.concat " " errors }
    }

let private createForm (t: Translations) (antiforgery: unit -> HtmlElement) (form': CreateEventForm) : HtmlElement =
    let errorsFor (fieldErrors: NewEventError list) =
        form'.Errors
        |> List.filter (fun e -> List.contains e fieldErrors)
        |> List.map (errorText t)

    section (class' = "create-event", id = "create-event") {
        h2 () { t.CreateEventHeading }

        if not form'.Errors.IsEmpty then
            p(class' = "form-errors").attr("role", "alert") { t.CreateEventHasErrors }

        // novalidate: the server's messages are shown instead of the browser's, the same with and without JS
        form(method = "post", action = "/events").attr("novalidate", "novalidate") {
            antiforgery ()

            field
                "event-shortname"
                "shortName"
                t.ShortNameLabel
                (Some(t.ShortNameHint BeerTasteStorage.MinShortNameLength BeerTasteStorage.MaxShortNameLength))
                (errorsFor [
                    NewEventError.ShortNameMissing
                    NewEventError.ShortNameInvalid
                    NewEventError.ShortNameTaken
                ])
                (fun el ->
                    el
                        .attr("type", "text")
                        .attr("required", "required")
                        .attr("autocomplete", "off")
                        .attr("autocapitalize", "none")
                        .attr("maxlength", string BeerTasteStorage.MaxShortNameLength))
                form'.ShortName

            field
                "event-description"
                "description"
                t.Description
                None
                (errorsFor [ NewEventError.DescriptionTooLong ])
                (fun el -> el.attr("type", "text").attr("maxlength", string BeerTasteStorage.MaxDescriptionLength))
                form'.Description

            field
                "event-date"
                "date"
                t.Date
                None
                (errorsFor [ NewEventError.DateInvalid ])
                (fun el -> el.attr("type", "date").attr("required", "required"))
                form'.Date

            button (type' = "submit") { t.CreateEventButton }
        }
    }

let private eventList (t: Translations) (events: BeerTaste list) : HtmlElement =
    section (class' = "your-events") {
        h2 () { t.YourEvents }

        table () {
            thead () {
                tr () {
                    th () { t.Name }
                    th () { t.Description }
                    th () { t.Date }
                    th () { "" }
                }
            }

            tbody () {
                for event in events do
                    tr () {
                        td () { a (href = $"/{event.BeerTasteGuid}") { event.ShortName } }
                        td () { event.Description }
                        td () { event.Date.ToString("yyyy-MM-dd") }

                        td () {
                            a (href = $"/{event.BeerTasteGuid}") { t.Home }
                            raw " · "
                            a (href = $"/{event.BeerTasteGuid}/admin") { t.Admin }
                        }
                    }
            }
        }
    }

let view (language: Language) (page: PageContext) (antiforgery: unit -> HtmlElement) (model: HomepageModel) =
    let t = getTranslations language

    html () {
        head () {
            meta (charset = "utf-8")
            meta (name = "viewport", content = "width=device-width, initial-scale=1")
            link (rel = "preconnect", href = "https://fonts.googleapis.com")
            link (rel = "preconnect", href = "https://fonts.gstatic.com", crossorigin = "true")
            link (rel = "stylesheet", href = "https://fonts.googleapis.com/css2?family=Noto+Color+Emoji&display=swap")
            link (rel = "stylesheet", href = mainCssHref)

            title () { raw t.BeerTastingResults }

            style () {
                raw
                    """
                h1 {
                    text-align: center;
                }
                .top-bar {
                    display: flex;
                    justify-content: flex-end;
                    align-items: center;
                    gap: 15px;
                    margin-bottom: 20px;
                }
                .welcome-content {
                    text-align: center;
                    padding: 40px 20px 20px;
                }
                .welcome-icon {
                    font-family: 'Noto Color Emoji', sans-serif;
                    font-size: 4em;
                    margin-bottom: 20px;
                }
                .welcome-text {
                    font-size: 1.2em;
                    color: #333333;
                    line-height: 1.6;
                    max-width: 600px;
                    margin: 0 auto;
                }
                .create-event, .your-events {
                    max-width: 40em;
                    margin: 20px auto;
                }
                .create-event form {
                    display: grid;
                    gap: 10px;
                    max-width: 24em;
                }
                .create-event .field {
                    display: grid;
                    gap: 2px;
                }
                .create-event small {
                    color: #555555;
                }
                .create-event button {
                    justify-self: start;
                    font-size: 1.1em;
                    padding: 8px 16px;
                    cursor: pointer;
                }
                .field-error, .form-errors {
                    color: #b00020;
                    font-weight: bold;
                    margin: 0;
                }
                """
            }
        }

        body () {
            div (class' = "top-bar") {
                // Login widget (reuse from Layout module)
                loginWidget page.Firebase t

                // Visually hidden label for accessibility (screen readers)
                label (for' = "language-selector", class' = "visually-hidden") { raw t.LanguageLabel }

                select (
                    id = "language-selector",
                    name = "language",
                    style = "padding: 5px; font-size: 1.2em;",
                    class' = "noto-color-emoji-regular"
                ) {
                    option (value = "en", selected = (language = English)) { raw "🇬🇧" }
                    option (value = "no", selected = (language = Norwegian)) { raw "🇳🇴" }
                }
            }

            h1 () { raw t.BeerTastingResults }

            div (class' = "welcome-content") {
                div (class' = "welcome-icon") { raw "🍺" }

                match model with
                | Visitor -> div (class' = "welcome-text") { p () { t.LoginToCreateEvent } }
                | NoVerifiedEmail -> div (class' = "welcome-text") { p () { t.CreateEventNeedsVerifiedEmail } }
                | SignedIn _ -> Fragment()
            }

            match model with
            | SignedIn(events, form') ->
                Fragment() {
                    if not events.IsEmpty then
                        eventList t events

                    createForm t antiforgery form'
                }
            | _ -> Fragment()

            // JavaScript for language switching
            script (src = "/js/language.js") { () }

            // Firebase scripts (reuse from Layout module)
            firebaseScripts page.Firebase t
        }
    }
