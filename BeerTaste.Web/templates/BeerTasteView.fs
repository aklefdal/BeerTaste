module BeerTaste.Web.Templates.BeerTasteView

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Templates.Layout
open BeerTaste.Web.Localization

/// Edit form for the description and date; global admins also edit the event admin email, the event admin sees
/// it read-only. The short name is the event's storage key and is never editable.
let private editForm (t: Translations) (beerTaste: BeerTaste) (forms: AdminForms) : HtmlElement =
    let adminEmail = beerTaste.AdminEmail |> Option.defaultValue ""

    section (class' = "admin-edit", id = "edit-event") {
        h2 () { t.EditEvent }

        form (method = "post", action = $"/{beerTaste.BeerTasteGuid}/admin/event") {
            forms.Antiforgery()

            label().attr("for", "event-description") { t.Description }

            input(type' = "text", id = "event-description", name = "description", value = beerTaste.Description)
                .attr("maxlength", string BeerTasteStorage.MaxDescriptionLength)

            label().attr("for", "event-date") { t.Date }

            input(type' = "date", id = "event-date", name = "date", value = beerTaste.Date.ToString("yyyy-MM-dd"))
                .attr("required", "required")

            match forms.Role with
            | GlobalAdmin ->
                Fragment() {
                    label().attr("for", "event-admin-email") { t.EventAdminLabel }
                    input (type' = "email", id = "event-admin-email", name = "adminEmail", value = adminEmail)
                    small () { t.EventAdminHelp }
                }
            | EventAdmin ->
                Fragment() {
                    span () { strong () { t.EventAdminLabel } }

                    span () { if adminEmail = "" then t.EventAdminNone else adminEmail }

                    small () { t.EventAdminReadOnly }
                }

            button (type' = "submit") { t.Save }
        }
    }

let view (beerTaste: BeerTaste) (language: Language) (page: PageContext) (adminForms: AdminForms option) =
    let t = getTranslations language

    layout beerTaste.ShortName beerTaste.BeerTasteGuid language page [
        h1 () { beerTaste.ShortName }

        match adminForms with
        | Some _ -> style () { raw adminFormStyles }
        | None -> Fragment()

        adminNotice adminForms

        table () {
            tbody () {
                tr () {
                    th () { raw t.Description }
                    td () { beerTaste.Description }
                }

                tr () {
                    th () { raw t.Date }
                    td () { raw (beerTaste.Date.ToString("yyyy-MM-dd")) }
                }
            }
        }

        match adminForms with
        | Some forms -> editForm t beerTaste forms
        | None -> Fragment()
    ]
