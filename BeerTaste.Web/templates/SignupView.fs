/// Public signup page at /{beerTasteGuid}/join: guests register as tasters (only in Setup) and are redirected
/// to their personal scoring page. Uses ScoringLayout: no third-party scripts, works without JavaScript.
module BeerTaste.Web.Templates.SignupView

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Localization
open BeerTaste.Web.Templates.ScoringLayout

/// The submitted values, kept so the form can be shown again with them.
type SignupValues = {
    Name: string
    Email: string
    BirthYear: string
}

module SignupValues =
    let empty = {
        Name = ""
        Email = ""
        BirthYear = ""
    }

type SignupModel = {
    BeerTasteGuid: string
    EventName: string
    Values: SignupValues
    Errors: TasterFieldError list
    /// True when the name is valid but another taster already has it
    NameTaken: bool
}

/// The translated message for a field error.
let errorText (t: Translations) (error: TasterFieldError) : string =
    match error with
    | NameMissing -> t.NameRequired
    | NameTooLong -> t.NameTooLong Tasters.MaxNameLength
    | NameInvalidCharacters -> t.NameInvalidCharacters
    | EmailMissing -> t.EmailRequired
    | EmailInvalid -> t.EmailInvalid
    | BirthYearMissing -> t.BirthYearRequired
    | BirthYearInvalid -> t.BirthYearInvalid

let private nameErrors (t: Translations) (model: SignupModel) =
    let fieldErrors =
        model.Errors
        |> List.filter (function
            | NameMissing
            | NameTooLong
            | NameInvalidCharacters -> true
            | _ -> false)
        |> List.map (errorText t)

    if model.NameTaken then
        fieldErrors @ [ t.NameTaken ]
    else
        fieldErrors

let private errorsFor (t: Translations) (model: SignupModel) (isField: TasterFieldError -> bool) =
    model.Errors
    |> List.filter isField
    |> List.map (errorText t)

/// A labelled input with hint and error messages linked through aria-describedby.
let private field
    (id: string)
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

    let withIf condition (name: string) (attrValue: string) (el: input) : input =
        if condition then el.attr (name, attrValue) else el

    let inputElement =
        input(id = id, name = id, value = value).attr("required", "required")
        |> withIf (not errors.IsEmpty) "aria-invalid" "true"
        |> withIf (describedBy <> "") "aria-describedby" describedBy
        |> configure

    div (class' = "field") {
        label().attr("for", id) { label' }

        match hint with
        | Some text -> span (id = hintId, class' = "hint") { text }
        | None -> Fragment()

        inputElement

        if not errors.IsEmpty then
            p (id = errorId, class' = "error") { String.concat " " errors }
    }

let private eventHeader (eventName: string) (heading: string) : HtmlElement =
    Fragment() {
        p (class' = "event") { eventName }
        h1 () { heading }
    }

/// The signup form, empty or shown again with the entered values and a message per invalid field.
let formView (language: Language) (antiforgery: HtmlElement) (model: SignupModel) =
    let t = getTranslations language
    let nameErrs = nameErrors t model

    let emailErrs =
        errorsFor t model (function
            | EmailMissing
            | EmailInvalid -> true
            | _ -> false)

    let yearErrs =
        errorsFor t model (function
            | BirthYearMissing
            | BirthYearInvalid -> true
            | _ -> false)

    let hasErrors =
        not (
            nameErrs.IsEmpty
            && emailErrs.IsEmpty
            && yearErrs.IsEmpty
        )

    layout language $"{t.SignupPageTitle} – {model.EventName}" [
        eventHeader model.EventName t.SignupHeading
        p () { t.SignupIntro }

        if hasErrors then
            p(class' = "errors").attr("role", "alert") { t.SignupFormHasErrors }

        // novalidate: the server's messages are shown instead of the browser's, the same with and without JS
        form(method = "post", action = $"/{model.BeerTasteGuid}/join").attr("novalidate", "novalidate") {
            antiforgery

            field
                "name"
                t.SignupName
                (Some t.SignupNameHint)
                nameErrs
                (fun (el: input) ->
                    el
                        .attr("type", "text")
                        .attr("autocomplete", "name")
                        .attr("autocapitalize", "words")
                        .attr("maxlength", string Tasters.MaxNameLength))
                model.Values.Name

            field
                "email"
                t.SignupEmail
                (Some t.SignupEmailHint)
                emailErrs
                (fun (el: input) ->
                    el
                        .attr("type", "email")
                        .attr("inputmode", "email")
                        .attr("autocomplete", "email")
                        .attr("autocapitalize", "none")
                        .attr("spellcheck", "false"))
                model.Values.Email

            field
                "birthYear"
                t.SignupBirthYear
                None
                yearErrs
                (fun (el: input) ->
                    el
                        .attr("type", "text")
                        .attr("inputmode", "numeric")
                        .attr("autocomplete", "bday-year")
                        .attr("pattern", "[0-9]{4}")
                        .attr("maxlength", "4"))
                model.Values.BirthYear

            button (type' = "submit", class' = "button") { t.SignupButton }
        }
    ]

/// Shown instead of the form when the event is no longer in Setup.
let closedView (language: Language) (eventName: string) =
    let t = getTranslations language

    layout language $"{t.SignupPageTitle} – {eventName}" [
        eventHeader eventName t.RegistrationClosed
        p () { t.RegistrationClosedHelp }
    ]

/// Shown when the email address was already registered. Never shows the existing taster's name or link.
let checkEmailView (language: Language) (eventName: string) (sent: bool) =
    let t = getTranslations language

    layout language $"{t.SignupPageTitle} – {eventName}" [
        eventHeader eventName t.CheckYourEmail
        p(class' = "status").attr("role", "status") {
            if sent then
                t.CheckYourEmailHelp
            else
                t.CheckYourEmailFailed
        }
    ]

/// A heading and a line of text on the signup layout (unknown event, rejected request).
let messageView (language: Language) (heading: string) (text: string) =
    layout language heading [ h1 () { heading }; p () { text } ]
