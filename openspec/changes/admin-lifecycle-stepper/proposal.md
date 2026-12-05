## Why

The admin dashboard shows the scoring state as a bold word ("Scoring open") above one or two buttons, followed by the score matrix. It does not show that running a tasting is a linear journey (Setup → Scoring → Closed → Presented), where the event is on that journey, which steps are done and which are still ahead, or what the admin is expected to do at this stage. The admin has to know the workflow in advance. Showing the lifecycle as a visual state machine, with "forward" and "back" moves, makes the dashboard self-explanatory and less dull.

## What Changes

- The "Scoring state" section of the dashboard is replaced by a **lifecycle stepper** at the top of the page: the four states in order, each with a short description. Steps before the current state are marked as done, the current state is highlighted, and later steps are marked as upcoming. Works without JavaScript and stacks vertically on narrow screens.
- The state commands are shown as **back and forward moves** under the stepper: a forward button on the right that names the next state ("Open scoring →", "Finish scoring →", "Mark as presented →") and a back button on the left ("← Reopen scoring", "← Back to closed"). Only the transitions the state machine allows are shown (no back move in `Setup` or `Scoring`, no forward move in `Presented`). The finish confirmation (missing scores) is shown in place of the moves, as today.
- A **"What now?" panel** next to/under the stepper explains the current stage and lists what the admin does here, with key figures and links:
  - `Setup`: number of beers and tasters with links to the Beers and Tasters pages, whether the minimum for opening scoring is met (two beers, two tasters), and a link to the signup QR code.
  - `Scoring`: overall progress (scores given of total) and how many tasters have scored every beer.
  - `Closed`: number of missing scores, and that the results can be checked and a test email sent before presenting.
  - `Presented`: links to the results, and whether the results email has been sent.
- The dashboard sections follow the lifecycle: signup (in `Setup`), results email (in `Closed`/`Presented`) and the score matrix come after the stepper; the score matrix is no longer shown in `Setup`, where no scores can exist yet.
- No change to the allowed transitions, the endpoints or what each state permits.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scoring-admin`: "Lifecycle controls" — the state is shown as a lifecycle stepper with back/forward moves and a "What now?" panel for the current state; "Score matrix" — not shown in `Setup`.

## Impact

- `BeerTaste.Common/ScoringState.fs`: pure helpers `ScoringState.all` (ordered states), `ScoringState.forward` / `ScoringState.backward` (the command for each move, if any); tests in `BeerTaste.Tests/ScoringStateTests.fs`.
- `BeerTaste.Web/templates/AdminView.fs`: new stepper, moves and "What now?" panel replacing `lifecycle`; section order; matrix hidden in `Setup`; styles.
- `BeerTaste.Web/Localization.fs`: step descriptions, "What now?" panel texts and step status texts for screen readers (English and Norwegian).
- No storage, endpoint or Console changes. Builds on `create-event-on-web` (implemented, not yet archived): its open-scoring requirements hint in `Setup` moves into the "What now?" panel.
