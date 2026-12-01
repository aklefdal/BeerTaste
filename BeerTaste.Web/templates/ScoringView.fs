/// The taster's mobile scoring page at /score/{token}: one beer per screen in Scoring,
/// a read-only list in Closed and a "not started" message in Setup.
module BeerTaste.Web.Templates.ScoringView

open Oxpecker.ViewEngine
open BeerTaste.Common
open BeerTaste.Web.Localization
open BeerTaste.Web.Templates.ScoringLayout

type ScoringModel = {
    Token: string
    /// The event, used for the results link once the results are presented
    BeerTasteGuid: string
    EventName: string
    TasterName: string
    State: ScoringState
    /// Beers of the event, sorted by beer number
    Beers: Beer list
    /// This taster's scores that have a value, by beer id
    Scores: Map<int, int>
    /// The beer to show; None when the event has no beers
    CurrentBeerId: int option
    /// True right after a score was saved (Post/Redirect/Get with ?saved=1)
    Saved: bool
}

/// Progressive enhancement: save a tapped score with fetch and update the page in place.
/// Without JavaScript (or without SubmitEvent.submitter) the form posts normally.
let private enhancementScript =
    """
(function () {
  var form = document.getElementById('score-form');
  var status = document.getElementById('status');
  if (!form || !status || !window.fetch || !window.FormData) return;
  function announce(text, cls) {
    status.textContent = '';
    status.className = 'status ' + cls;
    setTimeout(function () { status.textContent = text; }, 50);
  }
  form.addEventListener('submit', function (e) {
    var button = e.submitter;
    if (!button || button.name !== 'value') return;
    e.preventDefault();
    var data = new FormData(form);
    data.set('value', button.value);
    fetch(form.action, { method: 'POST', body: data, headers: { 'Accept': 'application/json' }, credentials: 'same-origin' })
      .then(function (r) { return r.json().then(function (body) { return { ok: r.ok, body: body }; }); })
      .then(function (res) {
        if (!res.ok) { announce(res.body.error || status.dataset.errorText, 'error'); return; }
        var value = String(res.body.value);
        form.querySelectorAll('button.score').forEach(function (b) {
          b.setAttribute('aria-pressed', b.value === value ? 'true' : 'false');
        });
        var link = document.querySelector('.overview a[data-beer="' + res.body.beerId + '"]');
        if (link) {
          link.classList.add('scored');
          var label = link.querySelector('.visually-hidden');
          if (label) label.textContent = status.dataset.scoredText;
          var mark = link.querySelector('.mark');
          if (mark) mark.textContent = '✓';
        }
        var count = document.getElementById('scored-count');
        if (count && res.body.scoredText) count.textContent = res.body.scoredText;
        announce(res.body.message, 'saved');
      })
      .catch(function () { announce(status.dataset.errorText, 'error'); });
  });
})();
"""

let private header (t: Translations) (model: ScoringModel) : HtmlElement =
    Fragment() {
        p (class' = "event") { model.EventName }
        h1 () { t.Greeting model.TasterName }
    }

let private beerDetails (beer: Beer) =
    [
        beer.Producer
        beer.BeerType
        $"%.1f{beer.ABV} %%"
    ]
    |> List.filter (fun s -> not (System.String.IsNullOrWhiteSpace s))
    |> String.concat " · "

let private scoringContent
    (t: Translations)
    (antiforgery: HtmlElement)
    (model: ScoringModel)
    (beer: Beer)
    : HtmlElement list =
    let index =
        model.Beers
        |> List.findIndex (fun b -> b.Id = beer.Id)

    let total = model.Beers.Length
    let current = model.Scores |> Map.tryFind beer.Id
    let previous = if index > 0 then Some model.Beers[index - 1] else None

    let next =
        if index < total - 1 then
            Some model.Beers[index + 1]
        else
            None

    let beerUrl (b: Beer) = $"/score/{model.Token}?beer={b.Id}"

    let statusText, statusClass =
        match current with
        | Some value when model.Saved -> t.SavedScore value, "status saved"
        | Some value -> $"{t.YourScore}: {value}", "status"
        | None -> t.NotScoredYet, "status"

    [
        header t model

        p (class' = "position") { $"{t.Beer} {index + 1} / {total}" }
        p(class' = "beer-number").attr("aria-hidden", "true") { string beer.Id }
        h2 (class' = "beer-name") { $"{beer.Id}. {beer.Name}" }
        p (class' = "beer-details") { beerDetails beer }

        p(id = "status", class' = statusClass)
            .attr("role", "status")
            .attr("aria-live", "polite")
            .attr("data-error-text", t.ScoreNotSaved)
            .attr("data-scored-text", t.Scored) {
            statusText
        }

        form (id = "score-form", method = "post", action = $"/score/{model.Token}") {
            antiforgery
            input (type' = "hidden", name = "beerId", value = string beer.Id)

            div(class' = "scores").attr("role", "group").attr("aria-label", t.YourScore) {
                for value in Scores.MinScore .. Scores.MaxScore do
                    button(type' = "submit", name = "value", value = string value, class' = "score")
                        .attr("aria-pressed", (if current = Some value then "true" else "false"))
                        .attr("aria-label", t.ScoreButtonLabel value beer.Id) {
                        span(class' = "check").attr("aria-hidden", "true") { "✓ " }
                        string value
                    }
            }
        }

        div (class' = "pager") {
            match previous with
            | Some b -> a (class' = "prev", href = beerUrl b) { $"← {t.Previous}" }
            | None -> span().attr("aria-hidden", "true") { $"← {t.Previous}" }

            match next with
            | Some b -> a (class' = "next", href = beerUrl b) { $"{t.Next} →" }
            | None -> span().attr("aria-hidden", "true") { $"{t.Next} →" }
        }

        nav().attr("aria-labelledby", "overview-heading") {
            h2 (id = "overview-heading") { t.AllBeers }
            p (id = "scored-count") { t.ScoredCount model.Scores.Count total }

            ol (class' = "overview") {
                for b in model.Beers do
                    let isScored = model.Scores.ContainsKey b.Id

                    li () {
                        let link =
                            a(href = beerUrl b, class' = (if isScored then "scored" else ""))
                                .attr("data-beer", string b.Id)

                        let link =
                            if b.Id = beer.Id then
                                link.attr ("aria-current", "page")
                            else
                                link

                        link {
                            span () { string b.Id }
                            span(class' = "mark").attr("aria-hidden", "true") { if isScored then "✓" else " " }
                            span (class' = "visually-hidden") { if isScored then t.Scored else t.NotScored }
                        }
                    }
            }
        }

        script () { raw enhancementScript }
    ]

let private closedContent (t: Translations) (model: ScoringModel) : HtmlElement list = [
    header t model
    p (class' = "status") { t.ScoringFinished }
    h2 () { t.YourScores }

    table () {
        tbody () {
            for beer in model.Beers do
                tr () {
                    td () { $"{beer.Id}. {beer.Name}" }

                    td (class' = "value") {
                        match model.Scores |> Map.tryFind beer.Id with
                        | Some value -> span () { string value }
                        | None ->
                            Fragment() {
                                span().attr("aria-hidden", "true") { "–" }
                                span (class' = "visually-hidden") { t.NotScored }
                            }
                    }
                }
        }
    }
]

let private setupContent (t: Translations) (model: ScoringModel) : HtmlElement list = [
    header t model
    p (class' = "status") { t.ScoringNotStarted }
    p () { t.ScoringNotStartedHelp }
    div (class' = "pager") { a (class' = "next", href = $"/score/{model.Token}") { t.Reload } }
]

let view (language: Language) (antiforgery: HtmlElement) (model: ScoringModel) =
    let t = getTranslations language

    let content =
        match
            model.State,
            model.CurrentBeerId
            |> Option.bind (fun id -> model.Beers |> List.tryFind (fun b -> b.Id = id))
        with
        | Setup, _ -> setupContent t model
        | Closed, _ -> closedContent t model
        | Presented, _ ->
            closedContent t model
            @ [
                // The layout sends no referrer, so following this link does not reveal the token
                div (class' = "pager") {
                    a (class' = "next", href = $"/{model.BeerTasteGuid}/results") { t.SeeResults }
                }
            ]
        | Scoring, Some beer -> scoringContent t antiforgery model beer
        | Scoring, None -> setupContent t model

    layout language $"{t.ScoringPageTitle} – {model.EventName}" content

/// Shown with status 404 for unknown or malformed tokens. Reveals nothing about events or tasters.
let invalidLinkView (language: Language) =
    let t = getTranslations language

    layout language t.LinkNotValid [
        h1 () { t.LinkNotValid }
        p () { t.LinkNotValidHelp }
    ]

/// Friendly error page when a score could not be saved (e.g. anti-forgery cookie missing).
let errorView (language: Language) (token: string option) (message: string) =
    let t = getTranslations language

    layout language t.ScoreNotSaved [
        h1 () { t.ScoreNotSaved }
        p () { message }

        match token with
        | Some tk -> div (class' = "pager") { a (class' = "next", href = $"/score/{tk}") { t.TryAgain } }
        | None -> Fragment()
    ]
