## Why

The event menu always shows "Scores" and "Results", even before scoring has opened. Before then there is nothing to see, and visitors who are not admins only get a "results not yet available" page until the results are presented. The links only clutter the menu and invite people to peek.

## What Changes

- The "Scores" link in the event menu is shown only once scoring has opened (`Scoring`, `Closed`, `Presented`).
- The "Results" link in the event menu is shown only once scoring is finished (`Closed`, `Presented`).
- Both links are also shown only to viewers who may see the pages: admins of the event as above, everyone else only when the event is `Presented` (today they get a link to a 403 page).
- Events without a stored state are `Presented`, so old events keep both links.
- The pages themselves and their access rules are unchanged: opening `/{guid}/scores` or `/{guid}/results` directly behaves as today.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `results-visibility`: new requirement that the event menu shows the Scores and Results links only when they are useful and visible to the viewer.

## Impact

- `BeerTaste.Common/ScoringState.fs`: pure rule for which menu links to show (state + admin or not), with tests.
- `BeerTaste.Web/templates/Layout.fs`: `PageContext` gets the event's scoring state; `topNavigation` hides the two links.
- `BeerTaste.Web/Program.fs`: `pageContext` fills in the state from the event it already gets.
- No change to routes, storage, translations or the Console.
