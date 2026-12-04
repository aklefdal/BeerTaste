module BeerTaste.Web.Templates.BeersView

open System.Globalization
open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Templates.Layout
open BeerTaste.Web.Localization

/// How the Beers page is rendered for an admin of the event: read-only, one row in edit mode, an add row at the
/// bottom, or one row asking to confirm its removal. Visitors always get `Viewing`.
type BeerRowMode =
    | Viewing
    | Editing of beerId: int * input: BeerInput * errors: BeerFieldError list
    | Adding of input: BeerInput * errors: BeerFieldError list
    | ConfirmingRemove of beerId: int

let private number (value: float) =
    value.ToString(CultureInfo.InvariantCulture)

/// The form values of a stored beer (numbers with a period).
let beerToInput (beer: Beer) : BeerInput = {
    Name = beer.Name
    BeerType = beer.BeerType
    Origin = beer.Origin
    Producer = beer.Producer
    ABV = number beer.ABV
    Volume = number beer.Volume
    Price = number beer.Price
    Packaging = beer.Packaging
}

/// The empty add row.
let emptyInput: BeerInput = {
    Name = ""
    BeerType = ""
    Origin = ""
    Producer = ""
    ABV = ""
    Volume = ""
    Price = ""
    Packaging = ""
}

/// The message for an invalid beer field.
let beerErrorText (t: Translations) (error: BeerFieldError) : string =
    match error with
    | BeerNameMissing -> t.BeerNameRequired
    | BeerFieldTooLong NameField -> t.BeerFieldTooLong t.Name Beers.MaxTextLength
    | BeerFieldTooLong BeerTypeField -> t.BeerFieldTooLong t.Type Beers.MaxTextLength
    | BeerFieldTooLong OriginField -> t.BeerFieldTooLong t.Origin Beers.MaxTextLength
    | BeerFieldTooLong ProducerField -> t.BeerFieldTooLong t.Producer Beers.MaxTextLength
    | BeerFieldTooLong PackagingField -> t.BeerFieldTooLong t.Packaging Beers.MaxTextLength
    | AbvInvalid -> t.BeerAbvInvalid
    | VolumeInvalid -> t.BeerVolumeInvalid
    | PriceInvalid -> t.BeerPriceInvalid

/// The form field name an error belongs to.
let private errorField (error: BeerFieldError) : string =
    match error with
    | BeerNameMissing
    | BeerFieldTooLong NameField -> "name"
    | BeerFieldTooLong BeerTypeField -> "beerType"
    | BeerFieldTooLong OriginField -> "origin"
    | BeerFieldTooLong ProducerField -> "producer"
    | BeerFieldTooLong PackagingField -> "packaging"
    | AbvInvalid -> "abv"
    | VolumeInvalid -> "volume"
    | PriceInvalid -> "price"

/// The id of the one form on the page; the inputs in the row's cells point to it with the `form` attribute.
let private formId = "beer-form"

/// Number of columns, including the action column.
let private columnCount = 10

/// The input cells of the edit or add row. `prefix` keeps the element ids unique (`beer-3`, `new-beer`).
let private inputCells (t: Translations) (prefix: string) (values: BeerInput) (errors: BeerFieldError list) =
    let invalid = errors |> List.map errorField |> List.distinct
    let firstInvalid = List.tryHead invalid

    let cell (name: string) (label: string) (value: string) (isNumber: bool) =
        let field =
            input(type' = "text", id = $"{prefix}-{name}", name = name, value = value)
                .attr("form", formId)
                .attr("aria-label", label)

        let field =
            if isNumber then
                field.attr("inputmode", "decimal").attr("class", "number")
            else
                field.attr ("maxlength", string Beers.MaxTextLength)

        let field =
            if name = "name" || isNumber then
                field.attr ("required", "required")
            else
                field

        let field =
            if List.contains name invalid then
                field.attr ("aria-invalid", "true")
            else
                field

        let field =
            if firstInvalid = Some name then
                field.attr ("autofocus", "autofocus")
            else
                field

        if isNumber then
            td (class' = "value") { field }
        else
            td () { field }

    Fragment() {
        cell "name" t.Name values.Name false
        cell "beerType" t.Type values.BeerType false
        cell "origin" t.Origin values.Origin false
        cell "producer" t.Producer values.Producer false
        cell "abv" t.AbvLabel values.ABV true
        cell "volume" t.VolumeLabel values.Volume true
        cell "price" t.Price values.Price true
        cell "packaging" t.Packaging values.Packaging false
    }

/// A full-width row below the edit or add row that lists the validation messages.
let private errorRow (t: Translations) (errors: BeerFieldError list) : HtmlElement =
    match errors with
    | [] -> Fragment()
    | errors ->
        tr (class' = "error-row") {
            td().attr("colspan", string columnCount).attr("role", "alert") {
                ul () {
                    for error in errors |> List.distinct do
                        li () { beerErrorText t error }
                }
            }
        }

/// A read-only beer row; admins get the edit and delete icons the state allows.
let private viewRow (t: Translations) (beerTaste: BeerTaste) (actions: bool) (beer: Beer) : HtmlElement =
    let guid = beerTaste.BeerTasteGuid
    let state = beerTaste.ScoringState

    tr (id = $"beer-{beer.Id}") {
        td () { raw (string beer.Id) }
        td () { beer.Name }
        td () { beer.BeerType }
        td () { beer.Origin }
        td () { beer.Producer }
        td (class' = "value") { raw $"%.1f{beer.ABV}%%" }
        td (class' = "value") { raw $"%.2f{beer.Volume} l" }
        td (class' = "value") { raw $"%.2f{beer.Price}" }
        td () { beer.Packaging }

        if actions then
            td (class' = "actions") {
                if BeerEdits.canEdit state then
                    Icons.iconLink $"/{guid}/beers?edit={beer.Id}#beer-{beer.Id}" $"{t.EditBeer} {beer.Id}" Icons.edit

                if BeerEdits.canAddOrRemove state then
                    Icons.iconLinkWith
                        "icon-button danger"
                        $"/{guid}/beers?remove={beer.Id}#beer-{beer.Id}"
                        $"{t.RemoveBeer} {beer.Id}"
                        Icons.delete
            }
    }

/// The row of the beer being edited: its cells are inputs, and the last cell holds the form.
let private editRow
    (t: Translations)
    (beerTaste: BeerTaste)
    (forms: AdminForms)
    (beerId: int)
    (values: BeerInput)
    (errors: BeerFieldError list)
    =
    let guid = beerTaste.BeerTasteGuid

    Fragment() {
        tr (id = $"beer-{beerId}", class' = "editing") {
            td () { raw (string beerId) }
            inputCells t $"beer-{beerId}" values errors

            td (class' = "actions") {
                form (id = formId, method = "post", action = $"/{guid}/admin/beer") {
                    forms.Antiforgery()
                    input (type' = "hidden", name = "beerId", value = string beerId)
                    Icons.iconButton $"{t.Save} ({t.EditBeer} {beerId})" Icons.save
                }

                Icons.iconLink $"/{guid}/beers#beer-{beerId}" $"{t.CancelEdit} ({t.EditBeer} {beerId})" Icons.cancel
            }
        }

        errorRow t errors
    }

/// The add row at the bottom of the table.
let private addRow (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) (values: BeerInput) errors =
    let guid = beerTaste.BeerTasteGuid

    Fragment() {
        tr (id = "new-beer", class' = "editing") {
            td () { t.NewBeer }
            inputCells t "new-beer" values errors

            td (class' = "actions") {
                form (id = formId, method = "post", action = $"/{guid}/admin/add-beer") {
                    forms.Antiforgery()
                    Icons.iconButton $"{t.Save} ({t.AddBeer})" Icons.save
                }

                Icons.iconLink $"/{guid}/beers" $"{t.CancelEdit} ({t.AddBeer})" Icons.cancel
            }
        }

        errorRow t errors
    }

/// The row of a beer whose removal must be confirmed.
let private confirmRemoveRow (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) (beer: Beer) =
    let guid = beerTaste.BeerTasteGuid

    tr(id = $"beer-{beer.Id}", class' = "confirm-row").attr("role", "alertdialog") {
        td () { raw (string beer.Id) }
        td().attr("colspan", string (columnCount - 2)) { t.ConfirmRemoveBeer beer.Id beer.Name }

        td (class' = "actions") {
            form (method = "post", action = $"/{guid}/admin/remove-beer") {
                forms.Antiforgery()
                input (type' = "hidden", name = "beerId", value = string beer.Id)
                input (type' = "hidden", name = "confirm", value = "yes")

                Icons.iconButtonWith
                    "icon-button danger"
                    $"{t.ConfirmRemoveBeerButton} ({t.RemoveBeer} {beer.Id})"
                    Icons.delete
            }

            Icons.iconLink $"/{guid}/beers#beer-{beer.Id}" $"{t.CancelEdit} ({t.RemoveBeer} {beer.Id})" Icons.cancel
        }
    }

/// The Beers page. Admins of the event (adminForms = Some) get the edit and delete icons and the "Add beer" link
/// that the state allows, and `mode` puts one row in edit, add or confirm-remove mode. Visitors always get the
/// read-only table, whatever the mode.
let view
    (beerTaste: BeerTaste)
    (language: Language)
    (page: PageContext)
    (beers: Beer list)
    (adminForms: AdminForms option)
    (mode: BeerRowMode)
    =
    let t = getTranslations language
    let state = beerTaste.ScoringState

    let actions =
        adminForms.IsSome
        && (BeerEdits.canEdit state
            || BeerEdits.canAddOrRemove state)

    let canAddOrRemove =
        adminForms.IsSome
        && BeerEdits.canAddOrRemove state

    let mode =
        match adminForms, mode with
        | Some _, Editing _ when BeerEdits.canEdit state -> mode
        | Some _, (Adding _ | ConfirmingRemove _) when canAddOrRemove -> mode
        | _ -> Viewing

    layout t.Beers beerTaste.BeerTasteGuid language page [
        h1 () { raw t.Beers }

        match adminForms with
        | Some _ ->
            Fragment() {
                style () { raw adminFormStyles }
                adminNotice adminForms
            }
        | None -> Fragment()

        div (class' = "table-scroll") {
            table (class' = "beer-table") {
                thead () {
                    tr () {
                        th () { raw t.Id }
                        th () { raw t.Name }
                        th () { raw t.Type }
                        th () { raw t.Origin }
                        th () { raw t.Producer }
                        th (class' = "value") { raw t.ABV }
                        th (class' = "value") { raw t.Volume }
                        th (class' = "value") { raw t.Price }
                        th () { raw t.Packaging }

                        if actions then
                            th (class' = "actions") { span (class' = "visually-hidden") { t.EditBeer } }
                    }
                }

                tbody () {
                    for beer in beers do
                        match adminForms, mode with
                        | Some forms, Editing(id, values, errors) when id = beer.Id ->
                            editRow t beerTaste forms id values errors
                        | Some forms, ConfirmingRemove id when id = beer.Id -> confirmRemoveRow t beerTaste forms beer
                        | _ -> viewRow t beerTaste actions beer

                    match adminForms, mode with
                    | Some forms, Adding(values, errors) -> addRow t beerTaste forms values errors
                    | _ -> Fragment()
                }
            }
        }

        match adminForms, mode with
        | Some _, Adding _ -> Fragment()
        | Some _, _ when canAddOrRemove ->
            a (href = $"/{beerTaste.BeerTasteGuid}/beers?add=1#new-beer", class' = "add-row-link") {
                Icons.add ()
                span () { t.AddBeer }
            }
        | Some _, _ when not (BeerEdits.canEdit state) -> p () { t.BeersLockedWhenPresented }
        | _ -> Fragment()
    ]
