## Context

`Layout.topNavigation` renders the event menu (Home, Beers, Tasters, Scores, Results, and Admin for admins of the event) on every page that uses `Layout.layout`. It only knows `PageContext` (`Firebase`, `AdminRole`), not the event's scoring state, so Scores and Results are always shown. Access to `/{guid}/scores` and `/{guid}/results*` is decided separately by `requireResultsVisible` with `ResultsVisibility.canSee isAdmin state` (admins always, others only in `Presented`).

`pageContext ctx (beerTaste: BeerTaste option)` builds the `PageContext` and already gets the event for every event page (from the cache, or from storage in `requireAdmin`). Pages without a known event (homepage, unknown event, `adminMessage … None`) pass `None`.

## Goals / Non-Goals

**Goals:**
- Show Scores only from `Scoring` on and Results only from `Closed` on.
- Never show a link that leads the viewer to the "not available yet" page.
- Keep the rule pure and unit-tested in Common.

**Non-Goals:**
- Changing who may open the pages (`requireResultsVisible`, `ResultsVisibility.canSee` stay as they are).
- Hiding Beers or Tasters, or changing the scoring page's own "See results" link or the dashboard's results links.
- Disabled/greyed-out links: hidden is simpler and reads cleaner on a phone.

## Decisions

### 1. Pure rule in Common
`ScoringState.fs` gets `module MenuLinks` with `showScores (isAdmin: bool) (state: ScoringState) : bool` and `showResults (isAdmin: bool) (state: ScoringState) : bool`:
- `showScores` = `state <> Setup && ResultsVisibility.canSee isAdmin state` → admin: `Scoring`/`Closed`/`Presented`; others: `Presented`.
- `showResults` = `(state = Closed || state = Presented) && ResultsVisibility.canSee isAdmin state` → admin: `Closed`/`Presented`; others: `Presented`.
- Reusing `canSee` keeps the menu and the access gate from disagreeing.
- *Alternative*: only the state rule (show Results in `Closed` to everyone). Rejected — non-admins would get a link to a 403 page, which is what this change removes.

### 2. `PageContext` carries the state
`Layout.PageContext` gets `ScoringState: ScoringState option`, filled by `pageContext` from the event it already receives (`beerTaste |> Option.map _.ScoringState`). `topNavigation` shows each link when the state is `Some s` and the rule holds for `isAdmin page`.
- `None` (no event known, e.g. an "event not found" page) hides both links: there is nothing to score or show.
- *Alternative*: pass the state as a separate argument to `layout`. Rejected — every page template would change; `PageContext` is already the per-request bag every page receives.
- Pages built through `eventPageContext` use the cached event (10-minute TTL), but every state change calls `dc.Invalidate`, so the menu follows the state at once.

## Risks / Trade-offs

- [Someone has bookmarked `/{guid}/scores` or `/{guid}/results`] → Direct URLs behave as today; only the menu changes.
- [Admins lose the Scores link in `Setup`] → In `Setup` scores cannot be entered and the matrix is empty; the dashboard is the place to work then.
- [Old events without a stored state] → They are `Presented`, so both links stay for everyone.
