/// Small inline SVG icons (no icon font or third-party script). The icons are decorative; the accessible name
/// sits on the link or button that holds them (`aria-label` and `title`).
module BeerTaste.Web.Templates.Icons

open Oxpecker.ViewEngine

let private svg (paths: string) : HtmlElement =
    raw
        $"""<svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">{paths}</svg>"""

/// Pencil
let edit () =
    svg """<path d="M12 20h9"/><path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z"/>"""

/// Trash can
let delete () =
    svg
        """<path d="M3 6h18"/><path d="M8 6V4h8v2"/><path d="M19 6l-1 14H6L5 6"/><path d="M10 11v6"/><path d="M14 11v6"/>"""

/// Check mark
let save () = svg """<path d="M20 6 9 17l-5-5"/>"""

/// Cross
let cancel () =
    svg """<path d="M18 6 6 18"/><path d="M6 6l12 12"/>"""

/// Plus
let add () =
    svg """<path d="M12 5v14"/><path d="M5 12h14"/>"""

/// A link shown as an icon, with CSS classes `cls`; `label` is its accessible name and tooltip.
let iconLinkWith (cls: string) (href: string) (label: string) (icon: unit -> HtmlElement) : HtmlElement =
    a(href = href, class' = cls, title = label).attr("aria-label", label) { icon () }

/// A link shown as an icon; `label` is its accessible name and tooltip.
let iconLink (href: string) (label: string) (icon: unit -> HtmlElement) : HtmlElement =
    iconLinkWith "icon-button" href label icon

/// A submit button shown as an icon, with CSS classes `cls`; `label` is its accessible name and tooltip.
let iconButtonWith (cls: string) (label: string) (icon: unit -> HtmlElement) : HtmlElement =
    button(type' = "submit", class' = cls, title = label).attr("aria-label", label) { icon () }

/// A submit button shown as an icon; `label` is its accessible name and tooltip.
let iconButton (label: string) (icon: unit -> HtmlElement) : HtmlElement = iconButtonWith "icon-button" label icon
