/// Admin dashboard at /{beerTasteGuid}/admin: lifecycle controls, score matrix and taster links.
module BeerTaste.Web.Templates.AdminView

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Templates.Layout
open BeerTaste.Web.Localization

/// A confirmation step the admin must answer before an action is carried out.
type AdminConfirm =
    /// Finish scoring although this many scores are missing
    | FinishMissing of missing: int
    /// Send scoring links to this many tasters; the names have no email address
    | SendLinks of count: int * withoutEmail: string list
    /// Send the results email to this many tasters; the names have no email address
    | SendResults of count: int * withoutEmail: string list
    /// Remove the taster with this name
    | RemoveTaster of name: string

type AdminModel = {
    BeerTaste: BeerTaste
    Beers: Beer list
    Tasters: Taster list
    Scores: Score list
    /// Scheme and host used to build absolute taster links, e.g. "https://beertaste.azurewebsites.net"
    BaseUrl: string
    /// An already translated message to show at the top of the page
    Notice: string option
    /// Renders a QR code for a URL as inline SVG
    QrSvg: string -> string
    /// True when SMTP is configured, so taster links can be sent by email
    EmailEnabled: bool
    /// Some when the admin must confirm an action before it is carried out
    Confirm: AdminConfirm option
}

/// The public signup URL of an event.
let signupUrl (baseUrl: string) (beerTasteGuid: string) = $"{baseUrl}/{beerTasteGuid}/join"

/// The results email is sent only after the results are presented.
let canSendResults (state: ScoringState) = state = Presented

/// The test email can be sent once scoring is finished, so the admin can check it before presenting.
let canSendTest (state: ScoringState) =
    match state with
    | Closed
    | Presented -> true
    | Setup
    | Scoring -> false

/// Formats a time in Norwegian time, which is where the tastings take place.
let formatTime (time: System.DateTimeOffset) : string =
    let local =
        try
            System.TimeZoneInfo.ConvertTime(time, System.TimeZoneInfo.FindSystemTimeZoneById "Europe/Oslo")
        with :? System.TimeZoneNotFoundException ->
            time

    local.ToString("yyyy-MM-dd HH:mm")

/// Taster links are only sent by email while they are useful: before and during scoring.
let canSendLinks (state: ScoringState) =
    match state with
    | Setup
    | Scoring -> true
    | Closed
    | Presented -> false

let private styles =
    """
.admin-notice { border: 3px solid #b00020; padding: 10px; font-weight: bold; }
.admin-state { font-size: 1.2em; }
.admin-actions form { display: inline-block; margin-right: 8px; }
.admin-actions button, .admin-confirm button { font-size: 1.1em; padding: 10px 18px; cursor: pointer; }
.admin-matrix td.missing { background: #fff3cd; outline: 2px dashed #8a6d00; outline-offset: -4px; }
.admin-matrix select { font-size: 1em; padding: 4px; }
.admin-matrix .progress { display: block; font-weight: normal; font-size: 0.9em; }
.js .cell-save { display: none; }
.taster-link { width: 22em; max-width: 100%; }
form.send-links { display: inline-block; }
.qr svg { width: 220px; height: 220px; background: #fff; }
.taster-edit form { display: grid; gap: 4px; max-width: 22em; margin: 8px 0; }
.taster-edit button { justify-self: start; margin-top: 6px; }
"""

let stateLabel (t: Translations) (state: ScoringState) =
    match state with
    | Setup -> t.StateSetup
    | Scoring -> t.StateScoring
    | Closed -> t.StateClosed
    | Presented -> t.StatePresented

/// Number of (beer, taster) pairs without a score value.
let missingCount (beers: Beer list) (tasters: Taster list) (scores: Score list) =
    let scored =
        scores
        |> List.filter (fun s -> s.ScoreValue.IsSome)
        |> List.map (fun s -> s.BeerId, s.TasterName)
        |> Set.ofList

    [
        for beer in beers do
            for taster in tasters do
                if not (scored.Contains(beer.Id, taster.Name)) then
                    yield ()
    ]
    |> List.length

let private stateForm (guid: string) (antiforgery: unit -> HtmlElement) (command: string) (label: string) =
    form (method = "post", action = $"/{guid}/admin/state") {
        antiforgery ()
        input (type' = "hidden", name = "command", value = command)
        button (type' = "submit") { label }
    }

let private lifecycle (t: Translations) (antiforgery: unit -> HtmlElement) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid

    section () {
        h2 () { t.ScoringStateLabel }
        p (class' = "admin-state") { strong () { stateLabel t model.BeerTaste.ScoringState } }

        match model.Confirm with
        | Some(FinishMissing missing) ->
            div(class' = "admin-confirm").attr("role", "alertdialog") {
                p () { strong () { t.ConfirmFinish missing } }

                form (method = "post", action = $"/{guid}/admin/state") {
                    antiforgery ()
                    input (type' = "hidden", name = "command", value = "finish")
                    input (type' = "hidden", name = "confirm", value = "yes")
                    button (type' = "submit") { t.ConfirmFinishButton }
                    raw " "
                    a (href = $"/{guid}/admin") { t.Cancel }
                }
            }
        | _ ->
            div (class' = "admin-actions") {
                match model.BeerTaste.ScoringState with
                | Setup -> stateForm guid antiforgery "open" t.OpenScoring
                | Scoring -> stateForm guid antiforgery "finish" t.FinishScoring
                | Closed ->
                    Fragment() {
                        stateForm guid antiforgery "reopen" t.ReopenScoring
                        stateForm guid antiforgery "present" t.MarkAsPresented
                    }
                | Presented -> stateForm guid antiforgery "unpresent" t.BackToClosed
            }
    }

let private matrix (t: Translations) (antiforgery: unit -> HtmlElement) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid
    let editable = ScoreWrites.canWrite Actor.Admin model.BeerTaste.ScoringState

    let lookup =
        model.Scores
        |> List.map (fun s -> (s.BeerId, s.TasterName), s.ScoreValue)
        |> Map.ofList

    let valueOf (beer: Beer) (taster: Taster) =
        lookup
        |> Map.tryFind (beer.Id, taster.Name)
        |> Option.flatten

    let progress (taster: Taster) =
        model.Beers
        |> List.filter (fun b -> (valueOf b taster).IsSome)
        |> List.length

    section () {
        h2 () { t.Scores }

        table (class' = "admin-matrix") {
            thead () {
                tr () {
                    th () { t.Id }
                    th () { t.Name }

                    for taster in model.Tasters do
                        th (class' = "value") {
                            taster.Name
                            span (class' = "progress") { $"{progress taster} / {model.Beers.Length}" }
                        }
                }
            }

            tbody () {
                for beer in model.Beers do
                    tr (id = $"beer-{beer.Id}") {
                        td () { string beer.Id }
                        td () { beer.Name }

                        for taster in model.Tasters do
                            let value = valueOf beer taster

                            td (class' = (if value.IsNone then "value missing" else "value")) {
                                if editable then
                                    form (method = "post", action = $"/{guid}/admin/score") {
                                        antiforgery ()
                                        input (type' = "hidden", name = "tasterName", value = taster.Name)
                                        input (type' = "hidden", name = "beerId", value = string beer.Id)

                                        select(name = "value")
                                            .attr("aria-label", t.ScoreFor taster.Name beer.Id)
                                            .attr("data-autosubmit", "true") {
                                            option (value = "", selected = value.IsNone) { "–" }

                                            for v in Scores.MinScore .. Scores.MaxScore do
                                                option (value = string v, selected = (value = Some v)) { string v }

                                            // Legacy values outside 1-10 (e.g. 0) are shown so they are not silently lost
                                            match value with
                                            | Some v when not (Scores.isValidValue (Some v)) ->
                                                option (value = string v, selected = true) { string v }
                                            | _ -> ()
                                        }

                                        button (type' = "submit", class' = "cell-save") { t.Save }
                                    }
                                else
                                    match value with
                                    | Some v -> span () { string v }
                                    | None ->
                                        span (title = t.Missing) {
                                            span().attr("aria-hidden", "true") { "–" }
                                            span (class' = "visually-hidden") { t.Missing }
                                        }
                            }
                    }
            }
        }
    }

let private sendLinksForm
    (guid: string)
    (antiforgery: unit -> HtmlElement)
    (tasterName: string)
    (confirm: bool)
    (label: string)
    =
    form (method = "post", action = $"/{guid}/admin/send-links", class' = "send-links") {
        antiforgery ()
        // Empty taster name = all tasters
        input (type' = "hidden", name = "taster", value = tasterName)

        if confirm then
            input (type' = "hidden", name = "confirm", value = "yes")

        button (type' = "submit") { label }
    }

/// Edit form (name, email, birth year) for a taster until the results are presented, and Remove in Setup.
let private tasterEdit
    (t: Translations)
    (antiforgery: unit -> HtmlElement)
    (model: AdminModel)
    (taster: Taster)
    : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid
    let state = model.BeerTaste.ScoringState
    // Unique ids per taster row; the index keeps them valid HTML ids whatever the name contains
    let index =
        model.Tasters
        |> List.findIndex (fun x -> x.Name = taster.Name)

    let fieldId name = $"taster-{index}-{name}"

    Fragment() {
        if TasterEdits.canEdit state then
            details (class' = "taster-edit") {
                summary () { $"{t.EditTaster} {taster.Name}" }

                form (method = "post", action = $"/{guid}/admin/taster") {
                    antiforgery ()
                    input (type' = "hidden", name = "originalName", value = taster.Name)

                    label().attr("for", fieldId "name") { t.Name }

                    input(type' = "text", id = fieldId "name", name = "name", value = taster.Name)
                        .attr("required", "required")
                        .attr("maxlength", string Tasters.MaxNameLength)

                    label().attr("for", fieldId "email") { t.Email }

                    input (
                        type' = "email",
                        id = fieldId "email",
                        name = "email",
                        value = (taster.Email |> Option.defaultValue "")
                    )

                    label().attr("for", fieldId "birthYear") { t.BirthYear }

                    input(
                        type' = "text",
                        id = fieldId "birthYear",
                        name = "birthYear",
                        value =
                            (taster.BirthYear
                             |> Option.map string
                             |> Option.defaultValue "")
                    )
                        .attr("inputmode", "numeric")
                        .attr("maxlength", "4")

                    button (type' = "submit") { t.Save }
                }
            }

        if TasterEdits.canAddOrRemove state then
            form (method = "post", action = $"/{guid}/admin/remove-taster", class' = "send-links") {
                antiforgery ()
                input (type' = "hidden", name = "taster", value = taster.Name)
                button (type' = "submit") { $"{t.RemoveTaster} {taster.Name}" }
            }
    }

/// Signup QR code and link, shown only while guests can sign up (Setup).
let private signup (t: Translations) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid

    if not (TasterEdits.canAddOrRemove model.BeerTaste.ScoringState) then
        Fragment()
    else
        let url = signupUrl model.BaseUrl guid

        section (id = "signup") {
            h2 () { t.SignupSection }
            p () { t.SignupSectionHelp }

            p () {
                input(type' = "text", value = url, class' = "taster-link")
                    .attr("readonly", "readonly")
                    .attr("aria-label", $"{t.SignupLink}: {url}")

                raw " "
                button(type' = "button").attr("data-copy", url).attr("data-copied-text", t.Copied) { t.CopyLink }
                raw " "
                a (href = $"/{guid}/admin/signup-qr") { t.ShowLargeQrCode }
            }

            div (class' = "qr") { raw (model.QrSvg url) }
        }

let private tasterLinks (t: Translations) (antiforgery: unit -> HtmlElement) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid

    let sendingAllowed =
        model.EmailEnabled
        && canSendLinks model.BeerTaste.ScoringState

    section (id = "taster-links") {
        h2 () { t.TasterLinks }

        match model.Confirm with
        | Some(RemoveTaster name) when TasterEdits.canAddOrRemove model.BeerTaste.ScoringState ->
            div(class' = "admin-confirm").attr("role", "alertdialog") {
                p () { strong () { t.ConfirmRemoveTaster name } }

                form (method = "post", action = $"/{guid}/admin/remove-taster", class' = "send-links") {
                    antiforgery ()
                    input (type' = "hidden", name = "taster", value = name)
                    input (type' = "hidden", name = "confirm", value = "yes")
                    button (type' = "submit") { t.ConfirmRemoveTasterButton }
                }

                raw " "
                a (href = $"/{guid}/admin#taster-links") { t.Cancel }
            }
        | _ -> Fragment()

        if not model.EmailEnabled then
            p () { t.EmailNotConfigured }
        elif sendingAllowed then
            match model.Confirm with
            | Some(SendLinks(count, withoutEmail)) ->
                div(class' = "admin-confirm").attr("role", "alertdialog") {
                    p () { strong () { t.ConfirmSendLinks count } }

                    if not withoutEmail.IsEmpty then
                        p () { t.TastersWithoutEmail(String.concat ", " withoutEmail) }

                    sendLinksForm guid antiforgery "" true t.ConfirmSendLinksButton
                    raw " "
                    a (href = $"/{guid}/admin#taster-links") { t.Cancel }
                }
            | _ -> div (class' = "admin-actions") { sendLinksForm guid antiforgery "" false t.SendLinksToAll }

        table () {
            tbody () {
                for taster in model.Tasters do
                    tr () {
                        th () { taster.Name }

                        match taster.Token with
                        | None -> td () { t.NoLink }
                        | Some token ->
                            let url = $"{model.BaseUrl}/score/{token}"

                            td () {
                                input(type' = "text", value = url, class' = "taster-link")
                                    .attr("readonly", "readonly")
                                    .attr("aria-label", $"{taster.Name}: {url}")

                                raw " "

                                button(type' = "button").attr("data-copy", url).attr("data-copied-text", t.Copied) {
                                    t.CopyLink
                                }

                                raw " "

                                a(href = $"/score/{token}", target = "_blank").attr("rel", "noreferrer noopener") {
                                    t.OpenAs taster.Name
                                }

                                raw " "

                                if sendingAllowed then
                                    match taster.Email with
                                    | Some email when not (System.String.IsNullOrWhiteSpace email) ->
                                        sendLinksForm guid antiforgery taster.Name false t.SendLinkByEmail
                                    | _ -> span () { t.NoEmailAddress }

                                details () {
                                    summary () { t.ShowQrCode }
                                    div (class' = "qr") { raw (model.QrSvg url) }
                                }
                            }

                        td () { tasterEdit t antiforgery model taster }
                    }
            }
        }
    }

let private adminPostForm
    (guid: string)
    (antiforgery: unit -> HtmlElement)
    (action: string)
    (confirm: bool)
    (label: string)
    =
    form (method = "post", action = $"/{guid}/admin/{action}", class' = "send-links") {
        antiforgery ()

        if confirm then
            input (type' = "hidden", name = "confirm", value = "yes")

        button (type' = "submit") { label }
    }

/// Results email: shown once scoring is finished (Closed or Presented).
let private resultsEmail (t: Translations) (antiforgery: unit -> HtmlElement) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid
    let state = model.BeerTaste.ScoringState

    if not (canSendTest state) then
        Fragment()
    else
        section (id = "results-email") {
            h2 () { t.ResultsEmailHeading }

            match model.BeerTaste.ResultsSent with
            | Some(sentAt, count) -> p () { t.ResultsSentInfo (formatTime sentAt) count }
            | None -> p () { t.ResultsNotSentYet }

            if not model.EmailEnabled then
                p () { t.EmailNotConfigured }
            else
                match model.Confirm with
                | Some(SendResults(count, withoutEmail)) when canSendResults state ->
                    div(class' = "admin-confirm").attr("role", "alertdialog") {
                        p () { strong () { t.ConfirmSendResults count } }

                        match model.BeerTaste.ResultsSent with
                        | Some(sentAt, previous) ->
                            p () { strong () { t.ResultsPreviouslySent (formatTime sentAt) previous } }
                        | None -> Fragment()

                        if not withoutEmail.IsEmpty then
                            p () { t.TastersWithoutEmail(String.concat ", " withoutEmail) }

                        adminPostForm guid antiforgery "send-results" true t.ConfirmSendLinksButton
                        raw " "
                        a (href = $"/{guid}/admin#results-email") { t.Cancel }
                    }
                | _ ->
                    div (class' = "admin-actions") {
                        if canSendResults state then
                            adminPostForm guid antiforgery "send-results" false t.SendResultsEmail
                        else
                            p () { t.ResultsEmailNeedsPresented }

                        adminPostForm guid antiforgery "send-test" false t.SendTestEmail
                    }
        }

let view (language: Language) (page: PageContext) (antiforgery: unit -> HtmlElement) (model: AdminModel) =
    let t = getTranslations language
    let beerTaste = model.BeerTaste

    layout $"{t.Admin} – {beerTaste.ShortName}" beerTaste.BeerTasteGuid language page [
        style () { raw styles }
        h1 () { $"{t.Admin}: {beerTaste.ShortName}" }

        match model.Notice with
        | Some notice -> p(class' = "admin-notice").attr("role", "alert") { notice }
        | None -> Fragment()

        p (class' = "admin-actions") {
            a (href = $"/{beerTaste.BeerTasteGuid}#edit-event") { t.EditEventLink }
            raw " · "
            a (href = $"/{beerTaste.BeerTasteGuid}/beers") { t.EditBeersLink }
        }

        lifecycle t antiforgery model
        resultsEmail t antiforgery model
        matrix t antiforgery model
        signup t model
        tasterLinks t antiforgery model
        script (src = "/js/admin.js") { () }
    ]

/// Large signup QR code for a projector or TV (admin only).
let signupQrView (language: Language) (page: PageContext) (beerTaste: BeerTaste) (url: string) (qrSvg: string) =
    let t = getTranslations language

    layout $"{t.SignupSection} – {beerTaste.ShortName}" beerTaste.BeerTasteGuid language page [
        style () {
            raw
                """
.signup-qr { text-align: center; }
.signup-qr svg { width: min(75vh, 90vw); height: min(75vh, 90vw); background: #fff; }
.signup-qr .url { font-size: 1.4em; font-weight: bold; overflow-wrap: anywhere; }
"""
        }

        div (class' = "signup-qr") {
            h1 () { $"{beerTaste.ShortName}: {t.ScanToJoin}" }
            div () { raw qrSvg }
            p (class' = "url") { url }
        }
    ]

/// Shown (status 401) when nobody is logged in.
let loginRequiredView (beerTasteGuid: string) (language: Language) (page: PageContext) =
    let t = getTranslations language

    layout t.Admin beerTasteGuid language page [
        h1 () { t.LoginRequired }
        p () { t.LoginRequiredHelp }
        p () { a (href = $"/{beerTasteGuid}/admin") { t.Reload } }
    ]

/// Shown (status 403) when the user is logged in but not an admin.
let forbiddenView (beerTasteGuid: string) (language: Language) (page: PageContext) =
    let t = getTranslations language

    layout t.Admin beerTasteGuid language page [
        h1 () { t.Forbidden }
        p () { t.ForbiddenHelp }
    ]

/// Generic message page for admin errors (bad request, event not found).
let messageView (beerTasteGuid: string) (language: Language) (page: PageContext) (message: string) =
    let t = getTranslations language

    layout t.Admin beerTasteGuid language page [
        h1 () { message }
        p () { a (href = $"/{beerTasteGuid}/admin") { t.Reload } }
    ]
