## 0. Prerequisite

- [x] 0.1 `create-event-on-web` (archived 2026-12-05) task 3.3 (open-scoring hint in `AdminView.lifecycle`) is applied; this change moves that hint

## 1. Lifecycle moves in Common

- [ ] 1.1 In `ScoringState.fs` add `ScoringState.all` (`[ Setup; Scoring; Closed; Presented ]`), `ScoringState.forward` (`Setup → Open`, `Scoring → Finish`, `Closed → Present`, `Presented → None`) and `ScoringState.backward` (`Closed → Reopen`, `Presented → Unpresent`, otherwise `None`)
- [ ] 1.2 Tests in `ScoringStateTests.fs`: for every state, `forward` via `transition` gives the next state in `all` and `backward` the previous; no forward from `Presented`, no backward from `Setup`/`Scoring`; every command `transition` accepts from a state is that state's `forward` or `backward`

## 2. Translations

- [ ] 2.1 Add to `Translations` (English and Norwegian): `LifecycleHeading`, `StepSetupHelp`, `StepScoringHelp`, `StepClosedHelp`, `StepPresentedHelp`, `StepDone`, `StepCurrent`, `StepUpcoming`, `NowHeading`, `NowSetup`, `NowScoring`, `NowClosed`, `NowPresented`, `BeerCount: int -> string`, `TasterCount: int -> string`, `ReadyToOpen`, `ScoresGiven: int -> int -> string`, `TastersComplete: int -> int -> string`, `MissingScores: int -> string`, `AllScoresIn`, `CheckResultsBeforePresenting`, `ResultsArePublic`, link texts for signup QR, score matrix and results
- [ ] 2.2 Remove `ScoringStateLabel` (English and Norwegian); the dashboard was its only user

## 3. Dashboard

- [ ] 3.1 In `AdminView.fs` replace `lifecycle` with a stepper: `section.lifecycle` with `ol.lifecycle-steps`, one `li` per `ScoringState.all` with class `done`/`current`/`upcoming` by position, `aria-current="step"` on the current one, `aria-hidden` marker symbol (✓ / ● / ○), the state label, the step description and a visually hidden status text
- [ ] 3.2 Render the moves below the stepper from `ScoringState.backward`/`forward` with `stateForm` (back: secondary button left with `←`; forward: primary button right with `→`; arrows `aria-hidden`); keep the `FinishMissing` confirmation in place of the moves
- [ ] 3.3 Add the "What now?" panel (`section.lifecycle-now`) per state as in the design table; move the `OpenScoring.missingRequirements` hint into it; add a pure `completeTasters` helper next to `missingCount`; links to `/{guid}/beers`, `/{guid}/tasters`, `#signup`, `#scores`, `#results-email`, `/{guid}/results`
- [ ] 3.4 Reorder the page: links → lifecycle → signup → results email → matrix; give the matrix section `id="scores"` and do not render it in `Setup`
- [ ] 3.5 Styles in `AdminView.styles`: horizontal steps with connector line, amber current step, black done, grey upcoming; vertical stacking at ≤ 640px; primary/secondary move buttons; panel next to the stepper on wide screens; replace `.admin-state`

## 4. Documentation and verification

- [ ] 4.1 Update `CLAUDE.md` and `.github/copilot-instructions.md`: `ScoringState.all`/`forward`/`backward`, dashboard lifecycle stepper and "What now?" panel, matrix hidden in `Setup`
- [ ] 4.2 Run `.\Format.ps1`, `dotnet build` and `dotnet test`
- [ ] 4.3 Check manually in all four states (English and Norwegian, desktop and narrow width, with JavaScript off): step markings, only allowed moves, finish confirmation, panel figures and links; move forward and back through the whole lifecycle
