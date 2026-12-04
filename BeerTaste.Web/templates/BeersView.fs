module BeerTaste.Web.Templates.BeersView

open System.Globalization
open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Templates.Layout
open BeerTaste.Web.Localization

let private number (value: float) =
    value.ToString(CultureInfo.InvariantCulture)

/// The input fields of a beer form. `prefix` keeps the element ids unique per form.
let private beerFields (t: Translations) (prefix: string) (beer: Beer option) : HtmlElement =
    let fieldId name = $"{prefix}-{name}"

    let textValue (get: Beer -> string) =
        beer |> Option.map get |> Option.defaultValue ""

    let numberValue (get: Beer -> float) =
        beer
        |> Option.map (get >> number)
        |> Option.defaultValue ""

    let textField (name: string) (labelText: string) (value: string) (required: bool) =
        Fragment() {
            label().attr("for", fieldId name) { labelText }

            let field =
                input(type' = "text", id = fieldId name, name = name, value = value)
                    .attr("maxlength", string Beers.MaxTextLength)

            if required then
                field.attr ("required", "required")
            else
                field
        }

    let decimalField (name: string) (labelText: string) (value: string) =
        Fragment() {
            label().attr("for", fieldId name) { labelText }

            input(type' = "text", id = fieldId name, name = name, value = value)
                .attr("inputmode", "decimal")
                .attr("required", "required")
        }

    Fragment() {
        textField "name" t.Name (textValue _.Name) true
        textField "beerType" t.Type (textValue _.BeerType) false
        textField "origin" t.Origin (textValue _.Origin) false
        textField "producer" t.Producer (textValue _.Producer) false
        decimalField "abv" t.AbvLabel (numberValue _.ABV)
        decimalField "volume" t.VolumeLabel (numberValue _.Volume)
        decimalField "price" t.Price (numberValue _.Price)
        textField "packaging" t.Packaging (textValue _.Packaging) false
    }

/// Edit form (until the results are presented) and Remove button (Setup only) for one beer.
let private beerAdmin (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) (beer: Beer) : HtmlElement =
    let guid = beerTaste.BeerTasteGuid
    let state = beerTaste.ScoringState

    Fragment() {
        if BeerEdits.canEdit state then
            details (class' = "admin-edit") {
                summary () { $"{t.EditBeer} {beer.Id}" }

                form (method = "post", action = $"/{guid}/admin/beer") {
                    forms.Antiforgery()
                    input (type' = "hidden", name = "beerId", value = string beer.Id)
                    beerFields t $"beer-{beer.Id}" (Some beer)
                    button (type' = "submit") { t.Save }
                }
            }

        if BeerEdits.canAddOrRemove state then
            form (method = "post", action = $"/{guid}/admin/remove-beer", class' = "inline") {
                forms.Antiforgery()
                input (type' = "hidden", name = "beerId", value = string beer.Id)
                button (type' = "submit") { $"{t.RemoveBeer} {beer.Id}" }
            }
    }

let private confirmRemoveBox (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) (beer: Beer) =
    let guid = beerTaste.BeerTasteGuid

    div(class' = "admin-confirm").attr("role", "alertdialog") {
        p () { strong () { t.ConfirmRemoveBeer beer.Id beer.Name } }

        form (method = "post", action = $"/{guid}/admin/remove-beer", class' = "inline") {
            forms.Antiforgery()
            input (type' = "hidden", name = "beerId", value = string beer.Id)
            input (type' = "hidden", name = "confirm", value = "yes")
            button (type' = "submit") { t.ConfirmRemoveBeerButton }
        }

        raw " "
        a (href = $"/{guid}/beers") { t.Cancel }
    }

let private addForm (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) : HtmlElement =
    section (class' = "admin-edit", id = "add-beer") {
        h2 () { t.AddBeer }

        form (method = "post", action = $"/{beerTaste.BeerTasteGuid}/admin/add-beer") {
            forms.Antiforgery()
            beerFields t "new-beer" None
            button (type' = "submit") { t.AddBeer }
        }
    }

/// The Beers page. Admins of the event (adminForms = Some) also get edit forms, and in Setup an add form and
/// remove buttons; `confirmRemove` shows the confirmation for removing that beer.
let view
    (beerTaste: BeerTaste)
    (language: Language)
    (page: PageContext)
    (beers: Beer list)
    (adminForms: AdminForms option)
    (confirmRemove: int option)
    =
    let t = getTranslations language
    let state = beerTaste.ScoringState

    let editable =
        adminForms.IsSome
        && (BeerEdits.canEdit state
            || BeerEdits.canAddOrRemove state)

    layout t.Beers beerTaste.BeerTasteGuid language page [
        h1 () { raw t.Beers }

        match adminForms with
        | Some forms ->
            Fragment() {
                style () { raw adminFormStyles }
                adminNotice adminForms

                match
                    confirmRemove
                    |> Option.bind (fun id -> beers |> List.tryFind (fun b -> b.Id = id))
                with
                | Some beer when BeerEdits.canAddOrRemove state -> confirmRemoveBox t beerTaste forms beer
                | _ -> Fragment()
            }
        | None -> Fragment()

        table () {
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

                    if editable then
                        th () { span (class' = "visually-hidden") { t.EditBeer } }
                }
            }

            tbody () {
                for beer in beers do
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

                        match adminForms with
                        | Some forms when editable -> td () { beerAdmin t beerTaste forms beer }
                        | _ -> Fragment()
                    }
            }
        }

        match adminForms with
        | Some forms when BeerEdits.canAddOrRemove state -> addForm t beerTaste forms
        | Some _ when not (BeerEdits.canEdit state) -> p () { t.BeersLockedWhenPresented }
        | _ -> Fragment()
    ]
