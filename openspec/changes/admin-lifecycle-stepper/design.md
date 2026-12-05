## Context

`AdminView.lifecycle` renders `h2 "Scoring state"`, the state label in bold, an optional finish confirmation and the buttons for the allowed commands (via `stateForm`, POST `/{guid}/admin/state` with `command`). The lifecycle itself is the pure `ScoringState.transition` in Common:

```
Setup ──open──▶ Scoring ──finish──▶ Closed ──present──▶ Presented
                   ▲                  │  ▲                  │
                   └─────reopen───────┘  └────unpresent─────┘
```

It is linear: every state has at most one forward move and at most one back move, and back always returns to the previous step. That makes a stepper ("progress tracker") an exact picture of the state machine, not a simplification.

The `create-event-on-web` change (implemented, not yet archived) added a hint in `Setup` listing what is missing before scoring can open (`OpenScoring.missingRequirements`, two beers and two tasters). This change moves that hint, as it is in `AdminView.lifecycle` today, into the "What now?" panel.

The site's style (`wwwroot/main.css`) is plain black and white; the dashboard keeps its page-specific CSS in the `styles` string of `AdminView.fs`.

## Goals / Non-Goals

**Goals:**
- Show at a glance where the event is in its lifecycle, what is done and what is ahead.
- Present the state commands as moving forward or back along that line.
- Tell the admin what to do in the current state, with the relevant numbers and links.
- Stay server-rendered, accessible and working without JavaScript.

**Non-Goals:**
- Changing the state machine, the endpoints, the commands or any state rule.
- Live updates (polling/SignalR) of progress on the dashboard.
- Redesigning the score matrix, the Beers/Tasters pages or the site-wide look.
- Showing history (when each state was entered); it is not stored.

## Decisions

### 1. Move helpers in Common, derived from `transition`

Add to `module ScoringState`:
- `all : ScoringState list = [ Setup; Scoring; Closed; Presented ]` (the order of the stepper),
- `forward : ScoringState -> StateCommand option` (`Setup → Open`, `Scoring → Finish`, `Closed → Present`, `Presented → None`),
- `backward : ScoringState -> StateCommand option` (`Closed → Reopen`, `Presented → Unpresent`, otherwise `None`).

Tests assert that for every state `forward` leads (via `transition`) to the next element of `all`, `backward` to the previous one, and that every command `transition` accepts from a state is either `forward` or `backward` of it. This keeps the view free of lifecycle knowledge and fails a test if the state machine and the stepper drift apart.

Alternative: hard-code the buttons per state in the view, as today — rejected, because the stepper's "back/forward" semantics would then only exist in the template.

### 2. Stepper markup: an ordered list

```
<section class="lifecycle" aria-labelledby="lifecycle-heading">
  <h2 id="lifecycle-heading">Progress</h2>
  <ol class="lifecycle-steps">
    <li class="step done">      ✓ Setup        <small>Add beers and tasters…</small></li>
    <li class="step current" aria-current="step"> ● Scoring open <small>Tasters score…</small></li>
    <li class="step upcoming">  ○ Scoring finished …</li>
    <li class="step upcoming">  ○ Results presented …</li>
  </ol>
  <div class="lifecycle-moves">
    [← Back move]                         [Forward move →]
  </div>
</section>
```

- Done/current/upcoming is decided by index in `ScoringState.all` compared to the current state's index.
- Each step has a visually hidden status text ("completed", "current step", "not started"), so screen readers do not rely on colour or symbols; the symbols are `aria-hidden`.
- CSS: a horizontal flex row with a connector line between the step markers (`::before` on each `li` except the first) on wide screens; at ≤ 640px the list stacks vertically with the line on the left. Current step: amber accent (`#f2a900` marker, dark text, bold, light amber background); done: black marker with check; upcoming: grey outline. Colours meet contrast with text; the accent is only decoration.
- Steps are not links or buttons: a state can only be reached through its allowed move, so only the moves are interactive.

Alternative: an SVG state diagram with all five arrows — more faithful to "state machine" but harder to read on a phone, harder to make accessible, and the back arrows would always point to the previous step anyway. Rejected in favour of the stepper plus explicit back/forward buttons.

### 3. Back and forward moves

Rendered below the stepper by `ScoringState.backward`/`forward`, reusing `stateForm` (same POST, same `command` values: `open|finish|reopen|present|unpresent`). The forward button is primary (filled, right-aligned, `→` after the label); the back button is secondary (outlined, left-aligned, `←` before the label). Arrows are `aria-hidden`; the labels stay the existing `OpenScoring`, `FinishScoring`, `MarkAsPresented`, `ReopenScoring`, `BackToClosed`. The finish confirmation (`AdminConfirm.FinishMissing`) replaces the moves area, unchanged.

In `Setup` with missing requirements the forward button stays enabled; the hint in the "What now?" panel says what is missing and the server keeps refusing (the existing redirect with `missingbeers`/`missingtasters`). A disabled button would hide why, and the server is the authority anyway.

### 4. "What now?" panel

A `section class="lifecycle-now"` rendered next to the stepper (below it on narrow screens) with a heading "What now?" and, per state, a one-sentence explanation and a short list of facts/actions computed from the `AdminModel` (no new data loads):

| State | Content |
|---|---|
| `Setup` | "N beers" → `/{guid}/beers`; "N tasters" → `/{guid}/tasters`; signup QR → `#signup`; missing requirements (✓ when met, otherwise the `MissingBeers`/`MissingTasters` text) |
| `Scoring` | "X of Y scores given" (Y = beers × tasters); "K of N tasters have scored every beer"; link to `#scores`; link to Tasters page for taster links |
| `Closed` | number of missing scores (or "All scores are in"); scores can still be corrected in `#scores`; check the results (`/{guid}/results`) and send a test email (`#results-email`) before presenting |
| `Presented` | results are public: link to `/{guid}/results`; results email status (sent at/count, or not sent yet) → `#results-email` |

`missingCount` already exists; a small pure `completeTasters` helper in `AdminView` counts tasters without missing scores.

### 5. Section order and matrix visibility

Page order: title + notice → links (event/beers/tasters) → lifecycle (stepper, moves, "What now?" panel) → signup (`Setup`) → results email (`Closed`/`Presented`) → score matrix (not in `Setup`; gets `id="scores"`). In `Setup` there are no score rows until scoring opens (`Scores.ensureMatrix`), so the matrix would be an empty grid of dashes.

### 6. Localization

New `Translations` fields (English and Norwegian): `LifecycleHeading`, step descriptions `StepSetupHelp`, `StepScoringHelp`, `StepClosedHelp`, `StepPresentedHelp`, status texts `StepDone`, `StepCurrent`, `StepUpcoming`, `NowHeading`, the per-state explanations and the parameterised fact texts (`BeerCount: int -> string`, `TasterCount`, `ScoresGiven: int -> int -> string`, `TastersComplete: int -> int -> string`, `MissingScores: int -> string`, `AllScoresIn`, `CheckResultsBeforePresenting`, `ResultsArePublic`, `RequirementMet` etc.). `ScoringStateLabel` is only used by the dashboard's old state heading, so it is removed (English and Norwegian).

## Risks / Trade-offs

- [`create-event-on-web` is implemented but not archived, and its delta specs touch `scoring-admin` and `tasting-lifecycle` too] → archive it before this change, so this change's `scoring-admin` delta applies to the updated spec; its open-scoring hint is moved into the "What now?" panel, not duplicated.
- [Stepper suggests a strictly linear flow, but `Closed → Scoring` and `Presented → Closed` go back] → back moves are explicit buttons, and going back simply moves the highlight one step back; the done/current/upcoming rendering is purely positional, so it stays correct.
- [Legacy events without a stored state are `Presented`, so the stepper shows every step as done although they never ran through the web] → acceptable; it is the truth as far as the app is concerned.
- [More text on the dashboard] → descriptions are one short line per step; the "What now?" panel lists at most four items.

## Migration Plan

UI-only; deploy as usual. Rollback is reverting the commit. No data changes.

## Open Questions

None.
