/// Admin dashboard at /{beerTasteGuid}/admin: lifecycle controls, results email, score matrix and signup.
module BeerTaste.Web.Templates.AdminView

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Templates.Layout
open BeerTaste.Web.Localization

/// A confirmation step the admin must answer before an action is carried out.
type AdminConfirm =
    /// Finish scoring although this many scores are missing
    | FinishMissing of missing: int
    /// Send the results email to this many tasters; the names have no email address
    | SendResults of count: int * withoutEmail: string list

type AdminModel = {
    BeerTaste: BeerTaste
    Beers: Beer list
    Tasters: Taster list
    Scores: Score list
    /// Scheme and host used to build the absolute signup link, e.g. "https://beertaste.azurewebsites.net"
    BaseUrl: string
    /// An already translated message to show at the top of the page
    Notice: string option
    /// Renders a QR code for a URL as inline SVG
    QrSvg: string -> string
    /// True when SMTP is configured, so the results can be sent by email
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

let private styles =
    """
.admin-notice { border: 3px solid #b00020; padding: 10px; font-weight: bold; }
.admin-actions form { display: inline-block; margin-right: 8px; }
.admin-actions button, .admin-confirm button, .lifecycle-moves button { font-size: 1.1em; padding: 10px 18px; cursor: pointer; }
.admin-matrix td.missing { background: #fff3cd; outline: 2px dashed #8a6d00; outline-offset: -4px; }
.admin-matrix select { font-size: 1em; padding: 4px; }
.admin-matrix .progress { display: block; font-weight: normal; font-size: 0.9em; }
.js .cell-save { display: none; }
.taster-link { width: 22em; max-width: 100%; }
form.send-links { display: inline-block; }
.qr svg { width: 220px; height: 220px; background: #fff; }
.lifecycle-steps { list-style: none; display: flex; padding: 0; margin: 20px 0; }
.lifecycle-steps .step { flex: 1; position: relative; display: flex; flex-direction: column; align-items: center; text-align: center; padding: 0 8px; }
.lifecycle-steps .step:not(:last-child)::after { content: ""; position: absolute; top: 16px; left: calc(50% + 20px); width: calc(100% - 40px); height: 4px; background: #bbbbbb; }
.lifecycle-steps .step.done:not(:last-child)::after { background: #000000; }
.step-marker { position: relative; z-index: 1; flex-shrink: 0; box-sizing: border-box; width: 36px; height: 36px; border-radius: 50%; display: flex; align-items: center; justify-content: center; font-weight: bold; border: 3px solid #999999; background: #ffffff; color: #555555; }
.done .step-marker { background: #000000; border-color: #000000; color: #ffffff; }
.current .step-marker { background: #f2a900; border-color: #000000; color: #000000; box-shadow: 0 0 0 5px #ffe8a3; }
.step-body { margin-top: 10px; display: flex; flex-direction: column; gap: 4px; }
.step-help { font-size: 0.9em; }
.upcoming .step-body { color: #555555; }
.current .step-body strong { font-size: 1.1em; }
.lifecycle-moves { display: flex; flex-wrap: wrap; gap: 8px; margin: 16px 0; }
.lifecycle-moves .move-forward { margin-left: auto; }
.move-forward button { background: #000000; color: #ffffff; border: 2px solid #000000; }
.move-back button { background: #ffffff; color: #000000; border: 2px solid #000000; }
.lifecycle-now { border: 2px solid #000000; border-left: 10px solid #f2a900; padding: 4px 16px 8px; margin: 16px 0; }
.lifecycle-now h3 { margin: 8px 0; }
.lifecycle-now ul { padding-left: 20px; }
.lifecycle-now li { margin: 4px 0; }
@media (max-width: 640px) {
  .lifecycle-steps { flex-direction: column; }
  .lifecycle-steps .step { flex-direction: row; align-items: flex-start; text-align: left; padding: 0 0 20px 0; }
  .lifecycle-steps .step:not(:last-child)::after { top: 36px; left: 16px; width: 4px; height: auto; bottom: 0; }
  .step-body { margin: 6px 0 0 12px; }
  .lifecycle-moves .move-forward { margin-left: 0; }
}
"""

let stateLabel (t: Translations) (state: ScoringState) =
    match state with
    | Setup -> t.StateSetup
    | Scoring -> t.StateScoring
    | Closed -> t.StateClosed
    | Presented -> t.StatePresented

let private stepHelp (t: Translations) (state: ScoringState) =
    match state with
    | Setup -> t.StepSetupHelp
    | Scoring -> t.StepScoringHelp
    | Closed -> t.StepClosedHelp
    | Presented -> t.StepPresentedHelp

let private commandValue (command: StateCommand) =
    match command with
    | Open -> "open"
    | Finish -> "finish"
    | Reopen -> "reopen"
    | Present -> "present"
    | Unpresent -> "unpresent"

let private commandLabel (t: Translations) (command: StateCommand) =
    match command with
    | Open -> t.OpenScoring
    | Finish -> t.FinishScoring
    | Reopen -> t.ReopenScoring
    | Present -> t.MarkAsPresented
    | Unpresent -> t.BackToClosed

/// The (beer, taster) pairs that have a score value.
let private scoredPairs (scores: Score list) =
    scores
    |> List.filter (fun s -> s.ScoreValue.IsSome)
    |> List.map (fun s -> s.BeerId, s.TasterName)
    |> Set.ofList

/// Number of (beer, taster) pairs without a score value.
let missingCount (beers: Beer list) (tasters: Taster list) (scores: Score list) =
    let scored = scoredPairs scores

    [
        for beer in beers do
            for taster in tasters do
                if not (scored.Contains(beer.Id, taster.Name)) then
                    yield ()
    ]
    |> List.length

/// Number of tasters who have a score value for every beer.
let completeTasters (beers: Beer list) (tasters: Taster list) (scores: Score list) =
    let scored = scoredPairs scores

    tasters
    |> List.filter (fun taster ->
        beers
        |> List.forall (fun beer -> scored.Contains(beer.Id, taster.Name)))
    |> List.length

/// A back or forward move along the lifecycle: a POST of the state command.
let private moveForm (guid: string) (antiforgery: unit -> HtmlElement) (t: Translations) (forward: bool) command =
    form (method = "post", action = $"/{guid}/admin/state", class' = (if forward then "move-forward" else "move-back")) {
        antiforgery ()
        input (type' = "hidden", name = "command", value = commandValue command)

        button (type' = "submit") {
            if forward then
                Fragment() {
                    commandLabel t command
                    span().attr("aria-hidden", "true") { " →" }
                }
            else
                Fragment() {
                    span().attr("aria-hidden", "true") { "← " }
                    commandLabel t command
                }
        }
    }

/// The four states in order: done, current and upcoming steps.
let private stepper (t: Translations) (state: ScoringState) : HtmlElement =
    let current = ScoringState.all |> List.findIndex ((=) state)

    ol (class' = "lifecycle-steps") {
        for index, step in List.indexed ScoringState.all do
            let status, marker, statusText =
                if index < current then
                    "done", "✓", t.StepDone
                elif index = current then
                    "current", string (index + 1), t.StepCurrent
                else
                    "upcoming", string (index + 1), t.StepUpcoming

            let item = li (class' = $"step {status}")

            let item =
                if index = current then
                    item.attr ("aria-current", "step")
                else
                    item

            item {
                span(class' = "step-marker").attr("aria-hidden", "true") { marker }

                span (class' = "step-body") {
                    strong () { stateLabel t step }
                    span (class' = "visually-hidden") { $" ({statusText})" }
                    span (class' = "step-help") { stepHelp t step }
                }
            }
    }

/// "What now?": what the admin does in the current state, with figures and links.
let private nowPanel (t: Translations) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid
    let beers = model.Beers
    let tasters = model.Tasters
    let total = beers.Length * tasters.Length
    let missing = missingCount beers tasters model.Scores

    section (class' = "lifecycle-now") {
        h3 () { t.NowHeading }

        match model.BeerTaste.ScoringState with
        | Setup ->
            Fragment() {
                p () { t.NowSetup }

                ul () {
                    li () { a (href = $"/{guid}/beers") { t.BeerCount beers.Length } }
                    li () { a (href = $"/{guid}/tasters") { t.TasterCount tasters.Length } }

                    match OpenScoring.missingRequirements beers.Length tasters.Length with
                    | [] -> li () { $"✓ {t.ReadyToOpen}" }
                    | missingRequirements ->
                        for requirement in missingRequirements do
                            li (class' = "open-requirement") {
                                match requirement with
                                | NeedsTwoBeers -> t.MissingBeers
                                | NeedsTwoTasters -> t.MissingTasters
                            }

                    li () { a (href = "#signup") { t.ShowSignupQr } }
                }
            }
        | Scoring ->
            Fragment() {
                p () { t.NowScoring }

                ul () {
                    li () { a (href = "#scores") { t.ScoresGiven (total - missing) total } }
                    li () { t.TastersComplete (completeTasters beers tasters model.Scores) tasters.Length }
                    li () { a (href = $"/{guid}/tasters") { t.HandOutLinks } }
                }
            }
        | Closed ->
            Fragment() {
                p () { t.NowClosed }

                ul () {
                    li () {
                        a (href = "#scores") {
                            if missing = 0 then
                                t.AllScoresIn
                            else
                                t.MissingScores missing
                        }
                    }

                    li () { a (href = $"/{guid}/results") { t.CheckResults } }
                    li () { a (href = "#results-email") { t.SendTestEmailLink } }
                }
            }
        | Presented ->
            Fragment() {
                p () { t.NowPresented }

                ul () {
                    li () { a (href = $"/{guid}/results") { t.OpenResults } }

                    li () {
                        a (href = "#results-email") {
                            match model.BeerTaste.ResultsSent with
                            | Some(sentAt, count) -> t.ResultsSentInfo (formatTime sentAt) count
                            | None -> t.ResultsNotSentYet
                        }
                    }
                }
            }
    }

/// The lifecycle as a stepper with back and forward moves, and the "What now?" panel.
let private lifecycle (t: Translations) (antiforgery: unit -> HtmlElement) (model: AdminModel) : HtmlElement =
    let guid = model.BeerTaste.BeerTasteGuid
    let state = model.BeerTaste.ScoringState

    section(class' = "lifecycle").attr("aria-labelledby", "lifecycle-heading") {
        h2 (id = "lifecycle-heading") { t.LifecycleHeading }
        stepper t state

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
            div (class' = "lifecycle-moves") {
                match ScoringState.backward state with
                | Some command -> moveForm guid antiforgery t false command
                | None -> ()

                match ScoringState.forward state with
                | Some command -> moveForm guid antiforgery t true command
                | None -> ()
            }

        nowPanel t model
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

    section (id = "scores") {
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
            raw " · "
            a (href = $"/{beerTaste.BeerTasteGuid}/tasters") { t.EditTastersLink }
        }

        lifecycle t antiforgery model
        signup t model
        resultsEmail t antiforgery model

        // No score rows exist before scoring opens (Scores.ensureMatrix), so the matrix starts in Scoring.
        if beerTaste.ScoringState <> Setup then
            matrix t antiforgery model
        script (src = "/js/copy.js") { () }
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

/// Large QR code of a taster's scoring link, for a taster to scan from the admin's screen (admin only). The link
/// itself is not shown as text.
let tasterQrView
    (language: Language)
    (page: PageContext)
    (beerTaste: BeerTaste)
    (tasterName: string)
    (index: int)
    (qrSvg: string)
    =
    let t = getTranslations language

    layout $"{tasterName} – {beerTaste.ShortName}" beerTaste.BeerTasteGuid language page [
        style () {
            raw
                """
.taster-qr { text-align: center; }
.taster-qr svg { width: min(75vh, 90vw); height: min(75vh, 90vw); background: #fff; }
"""
        }

        div (class' = "taster-qr") {
            h1 () { t.ScanToScore tasterName }
            div () { raw qrSvg }
            p () { a (href = $"/{beerTaste.BeerTasteGuid}/tasters#taster-{index}") { t.BackToTasters } }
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
