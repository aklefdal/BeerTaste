/// Minimal layout for the taster scoring page. Unlike Layout.fs it loads no third-party scripts, fonts
/// or styles (the URL contains the taster's secret token), sends no referrer and allows zoom.
module BeerTaste.Web.Templates.ScoringLayout

open Oxpecker.ViewEngine
open BeerTaste.Web.Localization

/// Inline, high-contrast CSS. Black on white (21:1), body 20 px, targets >= 64 px with >= 8 px gaps.
/// Score buttons are 2 columns below 360 px (to keep >= 56 px targets at 320 px) and 5 columns above.
let css =
    """
*, *::before, *::after { box-sizing: border-box; }
html { -webkit-text-size-adjust: 100%; text-size-adjust: 100%; }
body {
  margin: 0; padding: 12px; background: #fff; color: #000;
  font-family: system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;
  font-size: 20px; line-height: 1.4; max-width: 640px; margin-inline: auto;
}
h1 { font-size: 1.3em; margin: 0 0 4px; }
h2 { font-size: 1.15em; margin: 24px 0 8px; }
p { margin: 8px 0; }
a { color: #000; }
:focus-visible { outline: 4px solid #0040a0; outline-offset: 3px; }
.event { margin: 0; font-size: 0.9em; }
.position { font-weight: bold; margin: 12px 0 0; }
.beer-number { font-size: 3.5em; font-weight: 800; line-height: 1; margin: 4px 0; }
.beer-name { font-size: 1.3em; font-weight: bold; margin: 0; overflow-wrap: anywhere; }
.beer-details { margin: 4px 0 0; overflow-wrap: anywhere; }
.status { min-height: 1.6em; font-weight: bold; margin: 12px 0; padding: 8px 12px; border: 3px solid #000; }
.status.saved { background: #000; color: #fff; }
.status.error { border-style: dashed; }
.scores { display: grid; grid-template-columns: repeat(2, 1fr); gap: 8px; margin: 0; }
@media (min-width: 360px) { .scores { grid-template-columns: repeat(5, 1fr); } }
.score {
  min-height: 64px; min-width: 56px; font-size: 1.4em; font-weight: bold; font-family: inherit;
  background: #fff; color: #000; border: 3px solid #000; border-radius: 8px; padding: 0; cursor: pointer;
  touch-action: manipulation;
}
.score[aria-pressed="true"] { background: #000; color: #fff; }
.score .check { display: none; }
.score[aria-pressed="true"] .check { display: inline; }
.pager { display: flex; gap: 8px; margin: 16px 0; }
.pager a, .pager span, .button {
  flex: 1; display: flex; align-items: center; justify-content: center; min-height: 64px; padding: 8px;
  border: 3px solid #000; border-radius: 8px; font-weight: bold; text-decoration: none; color: #000; background: #fff;
}
.pager a.next { background: #000; color: #fff; }
.pager span { border-style: dashed; color: #444; }
.overview { list-style: none; padding: 0; margin: 0; display: grid; gap: 8px;
  grid-template-columns: repeat(auto-fill, minmax(64px, 1fr)); }
.overview a {
  display: flex; flex-direction: column; align-items: center; justify-content: center; min-height: 64px;
  border: 3px dashed #000; border-radius: 8px; text-decoration: none; color: #000; font-weight: bold;
}
.overview a.scored { border-style: solid; }
.overview a[aria-current="page"] { background: #000; color: #fff; }
.visually-hidden {
  position: absolute; width: 1px; height: 1px; padding: 0; margin: -1px; overflow: hidden;
  clip: rect(0, 0, 0, 0); white-space: nowrap; border: 0;
}
.field { margin: 16px 0; }
.field label { display: block; font-weight: bold; margin-bottom: 4px; }
.field .hint { display: block; font-size: 0.9em; margin: 0 0 6px; }
.field input {
  display: block; width: 100%; min-height: 56px; padding: 8px 12px; font: inherit; color: #000; background: #fff;
  border: 3px solid #000; border-radius: 8px;
}
.field input[aria-invalid="true"] { border-style: dashed; border-width: 4px; }
.field .error, .errors { font-weight: bold; margin: 6px 0 0; }
.field .error::before { content: "⚠ "; }
.errors { padding: 8px 12px; border: 3px dashed #000; }
button.button { width: 100%; font: inherit; font-weight: bold; cursor: pointer; background: #000; color: #fff; }
table { border-collapse: collapse; width: 100%; }
th, td { text-align: left; padding: 8px; border-bottom: 2px solid #000; vertical-align: top; }
td.value { text-align: right; font-weight: bold; white-space: nowrap; }
"""

let layout (language: Language) (pageTitle: string) (content: HtmlElement list) =
    let lang =
        match language with
        | English -> "en"
        | Norwegian -> "nb"

    html().attr("lang", lang) {
        head () {
            meta (charset = "utf-8")
            // Zoom is deliberately not restricted (no maximum-scale / user-scalable=no).
            meta (name = "viewport", content = "width=device-width, initial-scale=1")
            meta (name = "referrer", content = "no-referrer")
            meta (name = "robots", content = "noindex, nofollow")
            title () { pageTitle }
            style () { raw css }
        }

        body () {
            main () {
                for element in content do
                    element
            }
        }
    }
