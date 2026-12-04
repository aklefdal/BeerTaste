module BeerTaste.Web.Templates.TastersView

open System
open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Templates.Layout
open BeerTaste.Web.Localization

/// The raw form values of a taster row (name, email, birth year as typed).
type TasterInput = {
    Name: string
    Email: string
    BirthYear: string
}

/// How the Tasters page is rendered for an admin of the event: read-only, one row in edit mode, an add row at the
/// bottom, or one row asking to confirm its removal. Rows are keyed by the stored taster name. Visitors always get
/// `Viewing`.
type TasterRowMode =
    | Viewing
    | Editing of originalName: string * input: TasterInput * errors: TasterAdminError list
    | Adding of input: TasterInput * errors: TasterAdminError list
    | ConfirmingRemove of name: string

/// What the Tasters page needs to show the taster links to an admin of the event.
type TasterLinks = {
    /// Scheme and host used to build absolute scoring links, e.g. "https://beertaste.azurewebsites.net"
    BaseUrl: string
    /// True when SMTP is configured, so taster links can be sent by email
    EmailEnabled: bool
    /// Some (number of recipients, names without email) when the admin must confirm sending to all tasters
    ConfirmSendAll: (int * string list) option
}

/// Taster links are only sent by email while they are useful: before and during scoring.
let canSendLinks (state: ScoringState) =
    match state with
    | Setup
    | Scoring -> true
    | Closed
    | Presented -> false

/// The form values of a stored taster (the full email address).
let tasterToInput (taster: Taster) : TasterInput = {
    Name = taster.Name
    Email = taster.Email |> Option.defaultValue ""
    BirthYear =
        taster.BirthYear
        |> Option.map string
        |> Option.defaultValue ""
}

/// The empty add row.
let emptyInput: TasterInput = {
    Name = ""
    Email = ""
    BirthYear = ""
}

/// The message for an invalid taster field.
let tasterErrorText (t: Translations) (error: TasterAdminError) : string =
    match error with
    | Field NameMissing -> t.NameRequired
    | Field NameTooLong -> t.NameTooLong Tasters.MaxNameLength
    | Field NameInvalidCharacters -> t.NameInvalidCharacters
    | Field EmailMissing -> t.EmailRequired
    | Field EmailInvalid -> t.EmailInvalid
    | Field BirthYearMissing -> t.BirthYearRequired
    | Field BirthYearInvalid -> t.BirthYearInvalid
    | NameAlreadyTaken -> t.NameTaken
    | EmailAlreadyUsed -> t.EmailAlreadyUsed

/// The form field name an error belongs to.
let private errorField (error: TasterAdminError) : string =
    match error with
    | Field NameMissing
    | Field NameTooLong
    | Field NameInvalidCharacters
    | NameAlreadyTaken -> "name"
    | Field EmailMissing
    | Field EmailInvalid
    | EmailAlreadyUsed -> "email"
    | Field BirthYearMissing
    | Field BirthYearInvalid -> "birthYear"

/// The element id of a taster row: its position in the list (names are poor ids and fragments).
let rowId (index: int) : string = $"taster-{index}"

/// The id of the one form on the page; the inputs in the row's cells point to it with the `form` attribute.
let private formId = "taster-form"

/// Number of columns, including the action column.
let private columnCount = 4

/// The input cells of the edit or add row. `prefix` keeps the element ids unique (`taster-3`, `new-taster`).
let private inputCells (t: Translations) (prefix: string) (values: TasterInput) (errors: TasterAdminError list) =
    let invalid = errors |> List.map errorField |> List.distinct
    let firstInvalid = List.tryHead invalid

    let mark (name: string) (field: HtmlTag) : HtmlElement =
        let field =
            if List.contains name invalid then
                field.attr ("aria-invalid", "true")
            else
                field

        if firstInvalid = Some name then
            field.attr ("autofocus", "autofocus")
        else
            field

    let field (inputType: string) (name: string) (label: string) (value: string) =
        input(type' = inputType, id = $"{prefix}-{name}", name = name, value = value)
            .attr("form", formId)
            .attr("aria-label", label)

    let nameField =
        (field "text" "name" t.Name values.Name)
            .attr("maxlength", string Tasters.MaxNameLength)
            .attr("required", "required")

    let birthYearField =
        (field "text" "birthYear" t.BirthYear values.BirthYear)
            .attr("inputmode", "numeric")
            .attr("maxlength", "4")
            .attr("class", "number")

    Fragment() {
        td () { mark "name" nameField }
        td () { mark "email" (field "email" "email" t.Email values.Email) }
        td (class' = "value") { mark "birthYear" birthYearField }
    }

/// A full-width row below the edit or add row that lists the validation messages.
let private errorRow (t: Translations) (errors: TasterAdminError list) : HtmlElement =
    match errors with
    | [] -> Fragment()
    | errors ->
        tr (class' = "error-row") {
            td().attr("colspan", string columnCount).attr("role", "alert") {
                ul () {
                    for error in errors |> List.distinct do
                        li () { tasterErrorText t error }
                }
            }
        }

let private editUrl (guid: string) (taster: Taster) (index: int) =
    $"/{guid}/tasters?edit={Uri.EscapeDataString taster.Name}#{rowId index}"

let private removeUrl (guid: string) (taster: Taster) (index: int) =
    $"/{guid}/tasters?remove={Uri.EscapeDataString taster.Name}#{rowId index}"

/// True when an email with the scoring link can be sent to this taster from the Tasters page.
let private canEmailLink (links: TasterLinks) (state: ScoringState) (taster: Taster) =
    links.EmailEnabled
    && canSendLinks state
    && taster.Token.IsSome
    && (taster.Email
        |> Option.exists (String.IsNullOrWhiteSpace >> not))

/// The copy, QR code and email icons of a taster's scoring link (admins of the event only).
let private linkIcons
    (t: Translations)
    (beerTaste: BeerTaste)
    (forms: AdminForms)
    (links: TasterLinks)
    (taster: Taster)
    : HtmlElement =
    let guid = beerTaste.BeerTasteGuid

    match taster.Token with
    | None -> Fragment()
    | Some token ->
        Fragment() {
            Icons.copyButton $"{links.BaseUrl}/score/{token}" (t.CopyLinkOf taster.Name) t.Copied

            Icons.iconLink
                $"/{guid}/admin/taster-qr?name={Uri.EscapeDataString taster.Name}"
                (t.ShowQrCodeOf taster.Name)
                Icons.qrCode

            if canEmailLink links beerTaste.ScoringState taster then
                form (method = "post", action = $"/{guid}/admin/send-links") {
                    forms.Antiforgery()
                    input (type' = "hidden", name = "taster", value = taster.Name)
                    Icons.iconButton (t.SendLinkByEmailTo taster.Name) Icons.mail
                }
            elif
                links.EmailEnabled
                && canSendLinks beerTaste.ScoringState
            then
                // Keeps the edit and delete icons in line with the rows that have an email icon
                span(class' = "icon-placeholder").attr("aria-hidden", "true")
        }

/// A read-only taster row with the masked email; admins get the link icons and the edit and delete icons the
/// state allows.
let private viewRow
    (t: Translations)
    (beerTaste: BeerTaste)
    (admin: (AdminForms * TasterLinks) option)
    (index: int)
    (taster: Taster)
    =
    let guid = beerTaste.BeerTasteGuid
    let state = beerTaste.ScoringState

    tr (id = rowId index) {
        td () { taster.Name }

        td () {
            taster.Email
            |> Option.map Email.maskEmail
            |> Option.defaultValue ""
        }

        td (class' = "value") {
            raw (
                taster.BirthYear
                |> Option.map string
                |> Option.defaultValue ""
            )
        }

        match admin with
        | None -> Fragment()
        | Some(forms, links) ->
            td (class' = "actions") {
                linkIcons t beerTaste forms links taster

                if TasterEdits.canEdit state then
                    Icons.iconLink (editUrl guid taster index) $"{t.EditTaster} {taster.Name}" Icons.edit

                if TasterEdits.canAddOrRemove state then
                    Icons.iconLinkWith
                        "icon-button danger"
                        (removeUrl guid taster index)
                        $"{t.RemoveTaster} {taster.Name}"
                        Icons.delete
            }
    }

/// The row of the taster being edited: its cells are inputs, and the last cell holds the form.
let private editRow
    (t: Translations)
    (beerTaste: BeerTaste)
    (forms: AdminForms)
    (index: int)
    (originalName: string)
    (values: TasterInput)
    (errors: TasterAdminError list)
    =
    let guid = beerTaste.BeerTasteGuid
    let label = $"{t.EditTaster} {originalName}"

    Fragment() {
        tr (id = rowId index, class' = "editing") {
            inputCells t (rowId index) values errors

            td (class' = "actions") {
                form (id = formId, method = "post", action = $"/{guid}/admin/taster") {
                    forms.Antiforgery()
                    input (type' = "hidden", name = "originalName", value = originalName)
                    Icons.iconButton $"{t.Save} ({label})" Icons.save
                }

                Icons.iconLink $"/{guid}/tasters#{rowId index}" $"{t.CancelEdit} ({label})" Icons.cancel
            }
        }

        errorRow t errors
    }

/// The add row at the bottom of the table.
let private addRow (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) (values: TasterInput) errors =
    let guid = beerTaste.BeerTasteGuid

    Fragment() {
        tr (id = "new-taster", class' = "editing") {
            inputCells t "new-taster" values errors

            td (class' = "actions") {
                form (id = formId, method = "post", action = $"/{guid}/admin/add-taster") {
                    forms.Antiforgery()
                    Icons.iconButton $"{t.Save} ({t.AddTaster})" Icons.save
                }

                Icons.iconLink $"/{guid}/tasters" $"{t.CancelEdit} ({t.AddTaster})" Icons.cancel
            }
        }

        errorRow t errors
    }

/// The row of a taster whose removal must be confirmed.
let private confirmRemoveRow
    (t: Translations)
    (beerTaste: BeerTaste)
    (forms: AdminForms)
    (index: int)
    (taster: Taster)
    =
    let guid = beerTaste.BeerTasteGuid
    let label = $"{t.RemoveTaster} {taster.Name}"

    tr(id = rowId index, class' = "confirm-row").attr("role", "alertdialog") {
        td().attr("colspan", string (columnCount - 1)) { t.ConfirmRemoveTaster taster.Name }

        td (class' = "actions") {
            form (method = "post", action = $"/{guid}/admin/remove-taster") {
                forms.Antiforgery()
                input (type' = "hidden", name = "taster", value = taster.Name)
                input (type' = "hidden", name = "confirm", value = "yes")
                Icons.iconButtonWith "icon-button danger" $"{t.ConfirmRemoveTasterButton} ({label})" Icons.delete
            }

            Icons.iconLink $"/{guid}/tasters#{rowId index}" $"{t.CancelEdit} ({label})" Icons.cancel
        }
    }

/// The form that sends the scoring links to all tasters with an email address (`confirm` = the confirmed step).
let private sendAllForm (guid: string) (forms: AdminForms) (confirm: bool) (label: string) : HtmlElement =
    form (method = "post", action = $"/{guid}/admin/send-links", class' = "inline") {
        forms.Antiforgery()
        // Empty taster name = all tasters
        input (type' = "hidden", name = "taster", value = "")

        if confirm then
            input (type' = "hidden", name = "confirm", value = "yes")

        button (type' = "submit") { label }
    }

/// The confirmation step of sending the links to all tasters.
let private confirmSendAll (t: Translations) (guid: string) (forms: AdminForms) count (withoutEmail: string list) =
    div(class' = "admin-confirm").attr("role", "alertdialog") {
        p () { strong () { t.ConfirmSendLinks count } }

        if not withoutEmail.IsEmpty then
            p () { t.TastersWithoutEmail(String.concat ", " withoutEmail) }

        sendAllForm guid forms true t.ConfirmSendLinksButton
        raw " "
        a (href = $"/{guid}/tasters#send-links") { t.Cancel }
    }

/// The Tasters page. Admins of the event (adminForms and links = Some) get the link icons (copy, QR code, email),
/// the edit and delete icons and the "Add taster" link that the state allows, the "Send links to all" button and,
/// when `links.ConfirmSendAll` is set, its confirmation step; `mode` puts one row in edit, add or confirm-remove
/// mode. Visitors always get the read-only table, whatever the mode. Read-only rows show masked emails for everyone.
let view
    (beerTaste: BeerTaste)
    (language: Language)
    (page: PageContext)
    (tasters: Taster list)
    (adminForms: AdminForms option)
    (links: TasterLinks option)
    (mode: TasterRowMode)
    =
    let t = getTranslations language
    let guid = beerTaste.BeerTasteGuid
    let state = beerTaste.ScoringState
    let admin = Option.map2 (fun forms links -> forms, links) adminForms links

    let canAddOrRemove = admin.IsSome && TasterEdits.canAddOrRemove state

    let mode =
        match admin, mode with
        | Some _, Editing _ when TasterEdits.canEdit state -> mode
        | Some _, (Adding _ | ConfirmingRemove _) when canAddOrRemove -> mode
        | _ -> Viewing

    let sendingAllowed (links: TasterLinks) =
        links.EmailEnabled && canSendLinks state

    layout t.Tasters guid language page [
        h1 () { raw t.Tasters }

        match admin with
        | Some(forms, links) ->
            Fragment() {
                style () { raw adminFormStyles }
                adminNotice adminForms

                match links.ConfirmSendAll with
                | Some(count, withoutEmail) when sendingAllowed links -> confirmSendAll t guid forms count withoutEmail
                | _ -> Fragment()
            }
        | None -> Fragment()

        div (class' = "table-scroll") {
            table (class' = "edit-table") {
                thead () {
                    tr () {
                        th () { raw t.Name }
                        th () { raw t.Email }
                        th (class' = "value") { raw t.BirthYear }

                        if admin.IsSome then
                            th (class' = "actions") { span (class' = "visually-hidden") { t.EditTaster } }
                    }
                }

                tbody () {
                    for index, taster in List.indexed tasters do
                        match admin, mode with
                        | Some(forms, _), Editing(originalName, values, errors) when originalName = taster.Name ->
                            editRow t beerTaste forms index originalName values errors
                        | Some(forms, _), ConfirmingRemove name when name = taster.Name ->
                            confirmRemoveRow t beerTaste forms index taster
                        | _ -> viewRow t beerTaste admin index taster

                    match admin, mode with
                    | Some(forms, _), Adding(values, errors) -> addRow t beerTaste forms values errors
                    | _ -> Fragment()
                }
            }
        }

        match admin with
        | None -> Fragment()
        | Some(forms, links) ->
            Fragment() {
                div (id = "send-links", class' = "taster-links-actions") {
                    match mode with
                    | Adding _ -> Fragment()
                    | _ when canAddOrRemove ->
                        a (href = $"/{guid}/tasters?add=1#new-taster", class' = "add-row-link") {
                            Icons.add ()
                            span () { t.AddTaster }
                        }
                    | _ -> Fragment()

                    if not links.EmailEnabled then
                        p () { t.EmailNotConfigured }
                    elif
                        sendingAllowed links
                        && links.ConfirmSendAll.IsNone
                    then
                        sendAllForm guid forms false t.SendLinksToAll
                }

                if not (TasterEdits.canEdit state) then
                    p () { t.TastersLockedWhenPresented }

                script (src = "/js/copy.js") { () }
            }
    ]
